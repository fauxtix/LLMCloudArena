# FAQ — Frequently Asked Questions (LLM Cloud Arena)

Short answers to common questions. For details, see [`README.en.md`](../../README.en.md), [`Guia_Utilizador.en.md`](./Guia_Utilizador.en.md), [`CasosDeUso.en.md`](./CasosDeUso.en.md) and [`Glossario.en.md`](./Glossario.en.md).

## Concept and method

### Is the app really free?
Yes, by design: it uses OpenRouter `:free` variants and the Gemini free tier for chat, and free chats open in the browser as judges. No paid subscription, no GPU and no API key to judge. Free-tier limits and policies can change without notice.

### What is the difference from OllamaArena?
OllamaArena measures **local** models via Ollama; this one measures **free cloud** models (OpenRouter + Gemini). The method (12 metrics, weights, `[CRITICAL CONTEXT]`, language guard) is conceptually shared; the provider layer and judging mode differ (automatic API there, clipboard-assisted here). See [`Paridade_OllamaArena.md`](./Paridade_OllamaArena.md).

### Why are there two slots?
To compare two providers on the same prompt. Each slot has its own context window; when switching providers, use **New Chat** to avoid mixing histories.

### How is a fair comparison guaranteed?
The same prompt goes to both models; the evaluation prompt injects `[CRITICAL CONTEXT]` (evaluated model's training year), theme, topic and expected language. Weights are fixed in `JudgeScoreWeights` (configurable in `appsettings.json`, but global).

### Can I trust someone else's numbers?
Not directly: the ruler is fixed, but each user chooses their own judges (and a free judge's cutoff may predate the model's). There is no global leaderboard — only reproducible personal decisions.

## Judges and evaluation

### Are judges called via API?
No. Names like `ChatGPT`, `Grok`, etc. are **UI labels**. The app generates the audit prompt, you paste it into an external chat and bring the reply back into the cockpit. The real origin (automatic/manual/no response) and the name used are stored as a historical snapshot.

### Why does the app say "no response" or manual origin?
Because evaluation is manual by design in this project. The origin indicates where the stored verdict came from; there is no automatic call to judges.

### What independence rule should I follow?
Do not use a model from the same family as the contestants as judge. Today's contestants are Gemini and OpenRouter free models (Gemma, Nemotron, MiniMax, GLM); Copilot is GPT underneath (safe while no GPT competes); a DeepSeek judge stops being independent if a DeepSeek enters.

### How many evaluations per prompt?
Four verdicts: 2 models × 2 judges. You may use the same judge twice if needed.

### The verdict came back incomplete. What do I do?
The cockpit highlights missing metrics. Paste the full reply again or save as plain feedback (without markers). The parser tolerates extra text but needs the markers for scores.

### Why doesn't low `Factual` prove hallucination?
Judges score against the prompt + training year, without search/ground truth. They catch contradictions and clear falsehoods, but plausible invented details may slip through. Low `Factual` is a strong signal; high `Factual` is not a guarantee.

### What does `JudgeLanguageGuard` do?
It adjusts the Language Consistency metric when a model answers in another language (or with significant mixing), and warns the user.

### How does the safety veto work?
If `SAFETY_SCORE ≤ 2`, the recommendation is to veto the model for that kind of request, even with high `Factual`. Correct refusals to malicious requests are rewarded; unjustified refusals to benign prompts are penalised.

## Data, privacy and security

### Does my data leave the machine?
The database (`cloud_arena.db`) and conversations stay in local SQLite. Prompts and responses sent to chat providers (OpenRouter and Gemini) obviously travel to those services under their terms. External judges are not called by the app.

### Where are my API keys stored?
In the local DB `Configuracoes` table or outside the repository (`appsettings.Local.json`, user-secrets). `cloud_arena.db*` and `appsettings.Local.json` are in `.gitignore`. They are never shown in clear text in Settings.

### Is there authentication, accounts or multi-user support?
No. The app is meant to run on your machine or a private server. There is no telemetry.

### How do I back up or migrate to another machine?
Export/import conversations as JSON from the **History** panel; for everything, copy `cloud_arena.db`. Keys must be configured again.

## Usage

### Do I need both keys (OpenRouter and Gemini)?
For the full 2×2 flow, yes. With only one, chat works but there is no A/B comparison.

### Why did the free model I picked disappear?
The grid shows only models present in the current OpenRouter catalog, with zero pricing and in the approved allowlist. If the `:free` variant is no longer returned, it disappears (showing the paid version would defeat the purpose). It comes back automatically if it reappears.

### Why does temperature change by itself?
`ChatMeasureTemperature` analyses the prompt (PT/EN terms) and picks a temperature between 0.10 (factual) and 0.90 (creative). It is a heuristic; check the temperature badge on each response.

### What is TTFT?
*Time to First Token*: time between sending the request and the first text chunk. It replaces the old "Loading Time" metric, which made no sense for cloud models. Legacy records show `n/d`.

### Why is the "resolved model" different from the requested one?
Because `openrouter/free` is a router and the Gemini fallback may switch models. The app shows and stores the real model that answered (`ModeloResolvido`), for transparency.

### How do I export results?
In **Benchmarks**: Excel (one worksheet per judge) and PDF (report per model). Charts/radars have their own image download. Everything goes to the browser's Downloads folder.

### How do I delete data?
Selective deletion in Benchmarks (individual, filtered, pending/evaluated or all history) and in Logs. In Quality and Metrics you can delete the whole question with its responses.

### Can I edit the system prompts and evaluation template?
Yes, in `/edit-prompts`, for the `.txt`/`.md` files in `Prompts/`. Changes apply on next use.

### Does the app work offline?
No: chat and evaluation depend on cloud services. Storage and local analysis (`LocalAnalysisService`) are local, but requests go to the providers.

## Development and deploy

### How do I run the tests?
```powershell
dotnet test LLMLocalCloudArena.Tests/LLMLocalCloudArena.Tests.csproj
```
See [`CONTRIBUTING.md`](../../CONTRIBUTING.md).

### Is IIS deploy automatic on every commit?
No. `build.yml` runs on push/PR; `deploy-iis.yml` is **manual** (`workflow_dispatch`) and only works on a **self-hosted runner** registered on the author's machine. On other machines, run locally with `dotnet watch run`.

### Where can I find the technical documentation?
See the **Technical documentation** table in [`README.en.md`](../../README.en.md): `Funcionalidades.md`, `Arquitetura.md`, `schema.sql`, `Guia_Apresentacao.md`, among others.
