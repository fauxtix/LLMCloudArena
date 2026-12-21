# User Guide — LLM Cloud Arena

From zero to your first comparison in ~10 minutes. For scope and limits, see [`README.en.md`](../../README.en.md), [`CasosDeUso.en.md`](./CasosDeUso.en.md) and [`FAQ.en.md`](./FAQ.en.md).

## 1. Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download);
- An **OpenRouter** key (free) and a **Google Gemini** key (free tier) — both are needed for the 2×2 flow;
- A browser with two external chats open to act as judges (ChatGPT, Copilot, DeepSeek, Claude, Qwen…). No key or paid subscription required.

## 2. Run the application

```powershell
cd LLMLocalCloudArena
dotnet watch run
```

Open `https://localhost:7250` (or `http://localhost:5250`). The SQLite database `cloud_arena.db` is created automatically on first start.

## 3. Configure (`/settings-test`)

1. Open **Settings** in the side menu.
2. Under **AI Judges Configuration**, paste the OpenRouter and Gemini keys and save.
3. Under **OpenRouter chat model**, pick a free model from the allowlist (or `openrouter/free`).
4. Under **Gemini**, choose the model (`gemini-flash-latest` by default) or enable **Use only 'gemini-flash-latest'**.
5. Under **External judges (evaluators)**, keep or rename the labels (defaults `ChatGPT` and `Grok`).
   > **Independence rule:** do not pick a judge from the same family as the competing models (e.g. do not use Gemini/OpenRouter as judge; note Copilot is GPT underneath).
6. Click **Save**.

## 4. First conversation and A/B comparison

1. Open **Chat** (`/chat`) and type a prompt. The answer streams with time, tokens/s and temperature.
2. Click **Compare** (or **Repeat in other slot**): the same prompt is sent to the other provider in a fresh context.
3. View both answers side by side (model, time, tokens, tokens/s, temperature).
4. Both answers are stored under the same prompt, ready to evaluate.

## 5. Evaluate with two external judges (`/avaliacao`)

1. Open **Evaluation**. The 2×2 matrix shows what is left to evaluate (models × judges).
2. Click **Copy prompt** on a cell. The prompt includes fair context (`[CRITICAL CONTEXT]`), theme/topic and expected language.
3. Paste the prompt into the matching judge tab and submit.
4. Copy the judge's **full reply** and paste it into the cockpit.
5. Confirm that the 12 metrics and the Global score were recognised and review the recalculated score.
6. Click **Save and next** — the app advances to the next pending cell.
7. Repeat for the remaining verdicts (4 per prompt: 2 models × 2 judges).

> If you close the app, drafts remain in the browser. Incomplete verdicts can be fixed before saving.

## 6. Read the results

- **Benchmarks** (`/benchmark-evaluations`): grid with search/filters, **Topics** tab (best model per subject), **local analysis**, **Excel** and **PDF** export, selective deletion.
- **Quality and Metrics** (`/benchmarks`): per-question view, performance charts, radars per judge slot and detailed manual editing.
- **Dashboard** (`/dashboard`): summary cards, head-to-head, combined radar, score timeline and ranking table.

Excellence threshold used in badges: **≥ 4.0/5**.

## 7. Supporting features

| Feature | Where | Purpose |
|---|---|---|
| Model catalog | `/modelos-cloud` | See only approved free models and Artificial Analysis indices |
| Edit prompts | `/edit-prompts` | Adjust `Prompts/*.txt` (system prompt, evaluation template) |
| Test plan | `/plano-de-testes` | 15 validation cases with expected theme |
| How to compare models | `/comparar-modelos` | 5-step methodology and common pitfalls |
| System logs | `/system-logs` | Diagnose errors (Serilog in SQLite) |
| History | Chat → History | Reopen conversations, JSON export/import, browse benchmarks |

## 8. Best practices

- Use **New Chat** when switching provider/slot to avoid mixing contexts.
- Keep the same prompt for all candidate models.
- Evaluate all prompts with the same two judges before comparing numbers.
- Save screenshots/exports; free tiers change without notice.
- Never use a judge from the same family as the contestants.

## 9. Common problems

| Symptom | Likely cause | What to do |
|---|---|---|
| Chat does not answer | Missing/invalid key | Check `/settings-test` and the logs |
| A/B unavailable | Only one key configured | Configure the second key |
| Verdict not recognised | Pasted text without markers | Paste the full reply; or save as plain feedback |
| `:free` model disappeared | No longer available on OpenRouter | Pick another from the allowlist |
| Metric shows n/d | Old record without a measured value | Normal for legacy data |
| IIS deploy | Manual workflow on author's self-hosted runner | Run locally with `dotnet watch run` |

More answers in [`FAQ.en.md`](./FAQ.en.md).
