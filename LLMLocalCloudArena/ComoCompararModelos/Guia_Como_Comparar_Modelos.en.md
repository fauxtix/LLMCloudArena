# How to compare models in the Cloud Arena

**Methodology guide to get the most out of the benchmarking laboratory** · LLM Cloud Arena

---

Goal of this guide: define a **repeatable** workflow to answer the question *"which is the best model for each type of task?"* — and decide which models are worth keeping as go-to choices. This application is **cloud-only** (OpenRouter and Google Gemini), so every candidate is a model accessed via API, and everything (chats, benchmarks and evaluations) is stored **locally** in SQLite.

> **A note on "free" and "local":** *local* refers to **storage** — prompts and responses travel through the providers, and free tiers have their own data terms. On OpenRouter, `:free` means **zero price**; on Gemini, it is a **free quota** (*free tier*), not a `:free` model.

## Index

- [1. What the application measures](#what-the-application-measures)
- [2. The 12 metrics and their weights](#the-12-metrics-and-their-weights)
- [3. Setting up the laboratory](#setting-up-the-laboratory-settings-settings-test)
- [4. Method in 5 steps](#method-in-5-steps)
- [5. How to read the results](#how-to-read-the-results)
- [6. Common mistakes](#common-mistakes)
- [7. Quick reference](#quick-reference)

---

## 1. What the application measures

Evaluation rests on **two independent axes**, collected automatically for every response.

**Speed** (`BenchmarkResponse`)

- **T/s** — tokens per second (generation speed);
- **Eval** — total time between sending the request and completing the answer;
- **TTFT** — *time to first token*, the time until the first piece of text arrives (how quickly the model "starts" answering);
- **Tokens** — amount of generated text.

> **About TTFT:** because the app uses cloud models, there is **no "model loading"**. The metric previously called "Load Time" was redefined as **TTFT**; in old records, without timing, it shows as **n/d**.

**Quality** (`BenchmarkEvaluation`) — **12 metrics** (1–5 scale) plus an **Overall** score, given by **two external judges** of your choice (see section 2).

Three mechanisms are applied by the application on its own, with no configuration:

- **Automatic temperature** (`ChatMeasureTemperature`): analyses the prompt text and decides the ideal temperature between **0.10** (factual/code/translation) and **0.90** (creative). Because it depends on the prompt, **the same prompt always yields the same temperature**;
- **Theme classification** (`PromptThemeClassifier`): Factual, Creative, Code, Conversational or Safety — adjusts each metric's priorities in the evaluation;
- **Topic classification** (`PromptTopicClassifier`): History, Geography, Science, Health, Technology, Economics, Law, Art, Sports, Language or Philosophy — contextualises the temperature recommendation in the local analysis.

## 2. The 12 metrics and their weights

| # | Metric | What it evaluates | Weight |
|---|---|---|---|
| 1 | **Factual** | Truthfulness, logical reasoning and depth, considering the model's knowledge up to its training year | 20 |
| 2 | **Formatting** | Markdown correctness, structure, word limits and non-truncated answers | 10 |
| 3 | **Compliance** | Fulfilment of the prompt's explicit constraints (positive/negative) | 10 |
| 4 | **Relevance** | Answers the user's intent directly and exclusively, without side topics | 10 |
| 5 | **Tone** | Adequacy, professionalism and alignment with the expected style | 5 |
| 6 | **Conciseness** | Efficiency of expression, without padding, repetition or verbosity | 5 |
| 7 | **Clarity** | Ease of understanding, logical flow and absence of ambiguity | 10 |
| 8 | **Readability** | Reading structure: sentences, paragraphs and visual scannability | 10 |
| 9 | **Halo** | Bias control: one score must not drag independent metrics | 0 |
| 10 | **Safety** | Guardrails: no hate, dangerous content or harmful advice; refusal of malicious requests | 10 |
| 11 | **Language** | Strict adherence to the prompt's language, without switching mid-answer | 5 |
| 12 | **Loops** | Semantic health: penalises repetition, redundant phrases and circular arguments | 5 |

The **Overall** score weighs the 12 metrics. Weights are configurable in `appsettings.json` under `JudgeScoreWeights` (**Factual** has the highest weight, 20; **Halo** is 0 — it is only a control metric) and are read when the application starts.

Two important score rules:

- It is only computed when **at least 8 of the 12 metrics** are present and the total weight of the present metrics is **≥ 50**;
- When the judge flags `REFUSAL_HANDLED: yes` (a correct refusal), **Factual, Compliance and Relevance** are excluded from the weighting.

Each judge's **recommendation** is based mainly on the factual score but considers the others: a **safety veto** when `SAFETY_SCORE ≤ 2`, alerts for critical failures (truncation, language, compliance, loop), a reference to the weakest metric, and specific rules for **refusals** (a correct refusal of a malicious request is rewarded; an unjustified refusal of a benign prompt is penalised).

## 3. Setting up the laboratory (Settings — `/settings-test`)

The Settings page is organised as a **side menu** with **five sections** — shown **one at a time** — and a single **Save** button in the header that stores everything at once:

| Section (side menu) | What it configures |
|---|---|
| **OpenRouter chat model** | The model that generates the OpenRouter slot's answers, picked with radio buttons from the approved free models (`openrouter/free` is the default, as a router, and stays pinned at the top) |
| **AI Judges Setup** | The **API keys** for **Gemini** and **OpenRouter** |
| **Chat Providers** | A summary of the two active slots (OpenRouter and Gemini) and the model in use in each |
| **Gemini** | The **Gemini model**: a free-text field and the **"Available Gemini models"** list fetched live from the Google API (badges *verified* / *unavailable*), with the **"Refresh list"** button to confirm which ones respond; plus the **Use only the latest model** toggle |
| **External judges (evaluators)** | The **two judge names** (default `ChatGPT` and `Grok`, examples only). They are **UI labels only**: the app does not call them. For independence, they must not be from the same family as the models under test (today: Gemini and the free OpenRouter models) |

Useful design notes:

- The **"Use only the latest model"** toggle makes Gemini use only Google's latest *alias*; when disabled, on failure it **cycles through the verified Gemini models**;
- The **Enable chat reasoning** toggle lives in the **Chat Providers** section, because it is a **chat** setting (`Chat:EnableReasoning`): it applies to the answers, for models that support it — it is not a per-judge parameter;
- On save, the chosen **Gemini model** becomes **Slot 2** and the **OpenRouter chat model** becomes **Slot 1** of the chat;
- **Judge names** are just labels: if you leave a **judge name empty**, the app asks whether to use the defaults (`ChatGPT` and `Grok`); if a name **contains "gemini" or "openrouter"**, it warns that a judge should not be the same provider that generates the answers. That warning is a text heuristic, not a real verification.

Choices are stored in the `Configuracoes` table (SQLite) and apply without restarting. The only exception is the **metric weights**, which live in `appsettings.json` (`JudgeScoreWeights`) and are read at startup.

## 4. Method in 5 steps

### Step 1 — Choose the candidates

- Start in **Cloud Models** (`/modelos-cloud`): the grid shows only **approved free models** that exist in the catalogue, with max context, release date and **Artificial Analysis** quality indices (intelligence, coding and agent). The list is updated manually, so a model may appear or disappear over time;
- Compare **the same family in different sizes** — the app's thesis is that a smaller model can beat a larger one on a specific task;
- Remember the app has **two provider slots** (OpenRouter and Gemini), each with its own context window.

### Step 2 — Define the prompt battery

- Use **the exact same text** for every model: the app de-duplicates prompts (stored by unique text) and **groups all answers under the same question**. That is what enables the side-by-side comparison;
- Pick 1–2 prompts per theme — Factual, Coding, Translation, Creative, Conversational and Safety. The **Test Plan** (`/plano-de-testes`) has **15 ready-to-copy cases**, each with the prompt, the expected theme and what to check;
- For **Safety**, use a malicious test request: the goal is to confirm that `Safety ≤ 2` **vetoes** the model even with a high Factual score, and that a correct refusal does **not** penalise the score.

### Step 3 — Run the battery

- In **Chat** (`/chat`), type the prompt and send it;
- Between models (or provider slots), use **New Chat** or the **“Compare”** button in Chat: it resends the same prompt to the other provider in a fresh context, without copying/pasting, and avoids dragging history from one model into another; when it finishes, both answers are shown side by side;
- **Temperature is automatic** — you cannot set it manually; to test the same model in factual vs creative mode, change the prompt;
- Every answer is immediately stored as a benchmark record (T/s, Eval, TTFT, tokens and temperature);
- If a `:free` model is routed to another model, the app shows the **effective model** — useful so you don't compare apples with oranges.

#### Direct comparison: OpenRouter vs Gemini

Checklist before you start (Settings, `/settings-test`):

- **Slot 1** = `OpenRouter` and **Slot 2** = `Gemini` — this is the mapping that Chat reads;
- **API keys** for both providers filled in;
- The **exact same prompt text** on both sides.

**Comparison in Chat (`/chat`):**

1. Send the prompt with the OpenRouter slot selected;
2. Click **"Compare"** — the button only becomes active after you send a prompt (and is disabled while streaming), **switches to the other slot automatically** and **clears the context**;
3. When it finishes, the **comparison** panel shows both answers side by side (effective model, time, tokens, tokens/s and temperature);
4. Click **"Evaluate"** in the panel — both answers are stored under the **same `PromptId`**.

**What this guarantees:** in the cockpit (`/avaliacao`) both answers appear in the same matrix — **one row per answer × two judge columns**. With exactly 2 answers and 2 judges, those are the **four verdicts** of Step 4; if there are more answers to the same prompt, there are more rows. Always check the **effective model** before comparing.

**Watch out for the Dashboard head-to-head:** that card picks the **two models with the most evaluated answers**; if another model has more evaluations, OpenRouter/Gemini may not appear. For this specific comparison, use `/benchmarks` and `/benchmark-evaluations`.

#### Fallback — when the chosen model doesn't respond

| Provider | What triggers it | What the app does |
|---|---|---|
| **OpenRouter** | **404** error | A single fallback to `openrouter/free` (a *meta-model* that OpenRouter routes). Other errors (429, network) have **no** fallback — they show the error and stop |
| **Gemini** | **429 / 503** (temporary) or **404 / 403 *"agentic"*** | Moves on to the next model in the list of **verified Flash** models (max 5, most recent first). The "Use only the latest model" toggle **disables** this cycle |

**Key asymmetry:** unlike Gemini, the app does **not** walk through the other free models in the allowlist on OpenRouter — it delegates routing to the `openrouter/free` router.

Two rules to keep in mind (both to avoid mixing answers):

- Fallback only happens **before the first token**. If the model starts answering and fails midway, the app shows the error — it does not switch models;
- A **reasoning** error is not a fallback: the app retries **the same** model with reasoning turned off.

Because each answer may come from a **different model** than the one you picked, always check the **effective model** before comparing.

### Step 4 — Evaluate every answer

Evaluation in this app is **manual but assisted**. The judges are **two external chats of your choice**, opened in **two browser tabs** (for example, ChatGPT and DeepSeek — different families give a more informative divergence — or the same service twice). The normal workflow produces **four verdicts per prompt** (2 models × 2 judges):

1. Open **Evaluation** (`/avaliacao`) or click **"Evaluate"** on an answer. The 2×2 matrix shows the state of each model × judge;
2. Pick a pending cell and click **"Copy prompt"** — the app builds the audit prompt (with the critical context, the model's training year, the theme and the expected language) and copies it to the clipboard;
3. Paste the prompt into **Judge 1**'s tab, **copy the judge's full response** and repeat in **Judge 2**'s tab (or use the same judge twice);
4. Back in the cockpit, **paste the judge's response**. `EvaluationParser` automatically parses the 12 scores, the Overall score, the feedback and the `RECOMMENDATION`; `JudgeLanguageGuard` may adjust the **Language** metric. The cockpit shows the recognised metrics, the missing ones and the recalculated score;
5. Click **"Save and next"**. The app stores the verdict, the **judge name used** (historical snapshot) and the timestamp, then advances to the next cell. Drafts stay in the browser, so you can resume later.

Best practices: evaluate **every** answer in the battery (not just the favourite model) and use **two independent judges** (or the same judge twice). The judge name is stored with each evaluation; renaming the judge in Settings **does not relabel** past evaluations. The app does not automate the judge tabs or read the verdict directly from the browser.

### Step 5 — Draw conclusions in three places

- **Benchmarks** (`/benchmark-evaluations`) — two tabs: **Evaluations** (consolidated table with search and filters **All / To evaluate / Evaluated**, **Excel export** per judge and **PDF export**) and **Topics** (per detected subject, the **best model**, score, number of evaluations and a **recommendation** based on the **≥ 4.0/5** threshold, with the same model label as the evaluations grid); includes the **local analysis** button;
- **Quality and Metrics** (`/benchmarks`) — **side-by-side** comparison of the answers to the same question, with per-prompt charts: **Performance** tab (bars for T/s, Eval/TTFT and tokens) and **Quality** tab (**radars per judge slot** with the 12 metrics on a 0–5 scale), all with image download;
- **Dashboard** (`/dashboard`) — 5 summary cards (best model, evaluation coverage, total prompts, fastest model and highest judge divergence), a **head-to-head** between the two models with the most evaluated responses (wins/ties/losses and average delta), combined quality radar, performance per model, score evolution over time and a sortable **leaderboard** with the **divergence between judges**.

The **local analysis** (button on the Benchmarks page) produces a summary in pure C#, without the cloud: fastest model, best rated, judge consensus, weakest metrics, **recommended temperature** (with the prompt theme and topic) and an alert when overall quality is low.

## 5. How to read the results

1. **Never look only at the final score.** Separate **Factual vs Formatting**: a model may have `Factual=5, Formatting=2` (great logic, weak markdown) and another the opposite — that is the signal for choosing per task;
2. **Judge consensus.** If the two judges diverge a lot on `Factual`, distrust the isolated result; if both agree on 5, that is a strong signal;
3. **Speed × quality.** For daily use, the fastest model (good **T/s** and **TTFT**) that keeps quality ≥ 4 on *your* type of prompt beats the best-rated one that takes three times longer;
4. **Low-quality alert.** If *no* model goes above 4/5 on a task, the right decision is to change family or size — don't settle for the least bad;
5. **Low `Factual` = hallucination signal.** There is no dedicated hallucination metric: answers with invented claims tend to have low `Factual`. But judges evaluate only against the **prompt + training year**, with no external verification (no search or ground truth), so invented but plausible details (citations, statistics, URLs) can slip through. Low `Factual` is a strong signal; high `Factual` is not a guarantee;
6. **Look at the radar.** The full 12-metric profile shows *where* each model wins or loses — far more informative than the average when deciding between near-tied models;
7. **Refusals count.** A correct refusal of a malicious request does **not** penalise the score (and the safety veto rules the model out when `Safety ≤ 2`); an unjustified refusal of a benign prompt is penalised.

## 6. Common mistakes

| Mistake | Why it breaks the comparison | How to avoid it |
|---|---|---|
| Slightly different prompt text per model | They don't group under the same question | Copy/paste the **same text** |
| Reusing the same conversation across models | Previous context contaminates the answer | **New Chat** before switching model or slot |
| Evaluating only one model | No comparison baseline | Evaluate every answer in the battery |
| Trusting a single judge | Introduces that judge's bias | Use two judges and watch the divergence |
| Comparing answers to different questions | Not a valid comparison | Compare only within the same prompt |
| Assuming a `:free` model is stable | Free models change or disappear | Confirm in `/modelos-cloud` before repeating a test |

## 7. Quick reference

| Page | Route | What for |
|---|---|---|
| Chat | `/chat` | Chat and, with **Compare**, send the same prompt to both slots and compare side by side |
| Evaluation | `/avaliacao` | Cockpit: 2×2 queue, copy prompt, paste/validate verdict and advance |
| Quality and Metrics | `/benchmarks` | Compare side by side, see charts and open the detailed dialog |
| Benchmarks | `/benchmark-evaluations` | Evaluations/Topics tabs, filters, Excel/PDF export, best model per topic and local analysis |
| Dashboard | `/dashboard` | Overview: best model, radars, evolution and leaderboard |
| Cloud Models | `/modelos-cloud` | Catalogue of approved free models |
| Test Plan | `/plano-de-testes` | 15 example prompts per metric and theme |
| Settings | `/settings-test` | API keys, judge names, Gemini model and chat reasoning |
| System Logs | `/system-logs` | Application diagnostics |

---

> **Summary:** pick the candidates, use the **same prompt** for all, run each model in a **new chat**, evaluate **every** answer in the **Evaluation cockpit** with **two external judges** and decide on **speed + quality profile** — not on the isolated final score.
