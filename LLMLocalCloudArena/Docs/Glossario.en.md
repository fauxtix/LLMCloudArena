# Glossary — LLM Cloud Arena

Terms used in the application, documentation and twin repository (`fauxtix/OllamaArena`).

| Term | Meaning |
|---|---|
| **Slot 1 / Slot 2** | The two chat provider places (OpenRouter and Gemini). Each has its own context window. |
| **Dual-slot** | Architecture where the same prompt can be sent to both slots for A/B comparison. |
| **Prompt (entity)** | Unique record in `Prompts`, identified by its text (`IX_Prompts_TextoPrompt`); groups responses from several models via UPSERT. |
| **Response / Benchmark** | Record in `Respostas` linked to a prompt and a model, with performance metrics and (optionally) judge evaluation. |
| **ModeloResolvido** | The real model that produced the response when it differs from the requested one (e.g. `openrouter/free` router, Gemini fallback). |
| **Allowlist** | Curated list of manually approved `:free` models, because many catalog `:free` variants do not work in practice. |
| **Free tier** | Gemini's free plan, with request quotas — distinct from OpenRouter's `:free` (zero price per model). |
| **TTFT** | *Time to First Token*: time between sending and the first text chunk. Replaces the old "Loading Time". |
| **Eval / Response time** | Total time between sending the request and completing the response. |
| **Tokens/s** | Model generation speed. |
| **TamanhoTokens** | Number of tokens produced in the response. |
| **Temperature** | Creativity parameter (0.10–0.90), recommended automatically by `ChatMeasureTemperature`. |
| **Theme** | Prompt class in `PromptThemeClassifier`: Factual, Creative, Code, Conversational or Safety. Guides the judge prompt; does not change numeric weights. |
| **Topic** | Subject in `PromptTopicClassifier`: History, Geography, Science, Health, Technology, Economics, Law, Art, Sports, Language, Philosophy. Used in the Topics tab. |
| **External judge** | Browser chat chosen by the user (ChatGPT, Copilot, DeepSeek, Claude, Grok…). In the app it is only a label; it is not called via API. |
| **Judge snapshot** | Judge name stored at evaluation time (`Slot1JuizNome` / `Slot2JuizNome`); renaming the judge does not change old evaluations. |
| **Judge origin** | Where the verdict came from (`Slot1Origem` / `Slot2Origem`): automatic, manually pasted or no response. |
| **`[CRITICAL CONTEXT]`** | Block injected into the audit prompt with metadata (evaluated model's training year, theme, expected language) for fair evaluation. |
| **Training year** | The evaluated model's cutoff year, resolved by `TrainingYearResolver`. |
| **The 12 metrics** | Factual, Formatting, Compliance, Relevance, Tone, Conciseness, Clarity, Readability, Halo Effect, Safety, Language Consistency and Loop Detection (1–5 scale). |
| **Global score** | Weighted average of the 12 metrics in verdicts; the final score is computed by `ScoreCalculator`. |
| **JudgeScoreWeights** | Metric weights in `appsettings.json` (Factual 20, Halo Effect 0, etc.). Global, not theme-dependent. |
| **Halo Effect** | Bias-control metric with weight 0 in the final score. |
| **`REFUSAL_HANDLED` / RefusalHandled** | Flag that the judge acknowledged a refusal. A correct refusal to a malicious request is rewarded and excludes Factual/Compliance/Relevance from weighting; an unjustified refusal is penalised. |
| **Safety veto** | Recommendation rule: `SAFETY_SCORE ≤ 2` implies vetoing the model, even with high Factual. |
| **`RECOMMENDATION`** | Recommendation text produced by each judge and stored with the verdict. |
| **EvaluationParser** | Component that parses the judge's reply (12 scores, Global, feedback, recommendation). |
| **JudgeLanguageGuard** | Adjusts Language Consistency and warns when the response/verdict does not respect the expected language. |
| **ResponseLanguageChecker** | Detects responses in the wrong language and significant language mixing (≥4 occurrences and ≥8% of words). |
| **Evaluation Cockpit** | `/avaliacao` page with the 2×2 matrix and verdict queue, with drafts kept in the browser. |
| **Origin / automatic origin** | In this repo judges are manual; "automatic" is a state kept for conceptual compatibility with OllamaArena. |
| **LocalAnalysisService** | Pure C# analysis (no cloud) with conclusions, fastest model, best rated, judge divergence, recommended temperature. |
| **TopicInsightService** | Aggregates best model per topic, with excellence badge ≥ 4.0/5. |
| **JudgeConflictDetector** | Detects divergence/consensus between the two judges. |
| **Evaluation coverage** | Percentage of responses evaluated by at least one judge. |
| **Judge divergence** | Difference between the two judges' scores for the same model. |
| **`cloud_arena.db`** | Local SQLite database (not versioned). |
| **`Configuracoes`** | Key/value table with preferences (keys, models, judge names). |
| **`IX_Prompts_TextoPrompt`** | Unique index that supports the prompt UPSERT. |
| **Twin repo** | `fauxtix/OllamaArena`, the local laboratory with the same evaluation method. |
