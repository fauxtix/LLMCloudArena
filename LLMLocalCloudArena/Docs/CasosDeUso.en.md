# Use Cases, Personas and User Stories — LLM Cloud Arena

This document describes **who** uses the application, **what** they want to achieve and **how** the app helps them do it. It complements the [`Guia_Utilizador.md`](./Guia_Utilizador.md) (Portuguese), [`FAQ.md`](./FAQ.md) and the [`README.md`](../../README.en.md).

---

## 1. Personas

| Persona | Description | Main goal | Most relevant features |
|---|---|---|---|
| **Ana — daily user** | Wants to chat with free models without paying subscriptions; no complex setup. | Have a good free chat and, when in doubt, know which free model answers better. | Chat, Compare, History, Settings |
| **Bruno — technical decision-maker** | Picks the model for concrete team tasks (code, writing, factual questions) and needs data, not opinions. | Compare models with a reproducible method and pick a winner per prompt/topic. | Evaluation (cockpit), Benchmarks, Topics, Dashboard, exports |
| **Carla — curious developer** | Clones the repository to learn multi-provider integration in .NET/Blazor. | Understand SSE, fallbacks, context management and architecture. | Docs (`Funcionalidades`, `Arquitetura`), code, README |
| **Diogo — returning user** | Evaluated some prompts weeks ago and wants to continue/consult without losing data. | Resume saved conversations and evaluations. | History, cockpit drafts, local SQLite, JSON export/import |

---

## 2. User Stories (with acceptance criteria)

### US-01 — Chat with free models
*As a user, I want to send a prompt and receive the answer as a stream, so I can use the app as a daily chat.*

- **Acceptance criteria:**
  - The answer appears progressively on screen;
  - Model, response time and temperature used are shown;
  - The answer is automatically saved as a benchmark;
  - Generation can be cancelled at any time.

### US-02 — Compare two models on the same prompt
*As a decision-maker, I want to send the same prompt to both slots and see the answers side by side, without copy/paste.*

- **Acceptance criteria:**
  - **Repeat in other slot** and **Compare** are available from Chat;
  - Both answers are attached to the same (deduplicated) prompt;
  - The comparison view shows model, time, tokens, tokens/s and temperature;
  - Evaluation can be opened directly from the comparison.

### US-03 — Evaluate answers with two external judges
*As a decision-maker, I want to paste the verdict from two external chats and get the 12 scores parsed, avoiding manual transcription.*

- **Acceptance criteria:**
  - The cockpit shows the 2×2 matrix (models × judges);
  - The audit prompt includes `[CRITICAL CONTEXT]`, theme, topic and expected language;
  - The parser recognises the 12 metrics, Global score, feedback and `RECOMMENDATION`;
  - The app warns about missing metrics and recalculates the score before saving;
  - The judge name used is stored as a historical snapshot.

### US-04 — Understand why a model lost
*As a decision-maker, I want to see isolated metrics (Factual, Formatting, Safety, etc.) to distinguish substance from appearance.*

- **Acceptance criteria:**
  - Factual score, formatting score and final score are separated;
  - Each judge's recommendation and the weakest metric are shown;
  - `Halo Effect` has weight 0 and is a control metric only;
  - A correct refusal is not penalised in the weighted score.

### US-05 — Analyse results locally
*As a user, I want a smart summary of my data without sending anything to the cloud.*

- **Acceptance criteria:**
  - `LocalAnalysisService` produces conclusions (fastest model, best rated, judge divergence, etc.);
  - Analysis runs in pure C#, with no external calls;
  - It can be run from Benchmarks / Quality and Metrics.

### US-06 — See the best model per topic
*As a decision-maker, I want to know the best model for History, Science, Technology, etc.*

- **Acceptance criteria:**
  - The **Topics** tab groups by detected subject;
  - It shows best model, score, number of evaluations and recommendation badge (≥ 4.0/5);
  - It uses the same model label as the evaluations grid.

### US-07 — Export results to share
*As a decision-maker, I want to export to Excel and PDF to share with the team.*

- **Acceptance criteria:**
  - Excel with one worksheet per judge (Slot 1/Slot 2);
  - PDF with a detailed report per model;
  - Files are downloaded to the browser's Downloads folder.

### US-08 — Know which free model is available
*As a user, I want to see only free models that actually work.*

- **Acceptance criteria:**
  - The grid shows only models present in the current catalog, with zero pricing and in the approved allowlist;
  - Discontinued `:free` models disappear automatically;
  - Context, release date and Artificial Analysis indices are shown when available.

### US-09 — Adjust the AI behaviour
*As an advanced user, I want to edit system prompts and templates without leaving the app.*

- **Acceptance criteria:**
  - Editor for `.txt`/`.md` files in `Prompts/`;
  - Changes apply on the next use;
  - Save or cancel without accidental changes.

### US-10 — Recover from provider failures
*As a user, I want the app to handle transient errors automatically.*

- **Acceptance criteria:**
  - OpenRouter 404 → single fallback to `openrouter/free`;
  - Gemini 404/429/503 → cycle through alternative models;
  - 403 "agentic" → toast + next model in the fallback list;
  - 400 with "reasoning"/"thinking" → automatic retry with reasoning disabled and a warning;
  - The real model that answered (`ModeloResolvido`) is visible.

### US-11 — Diagnose problems
*As a user, I want to inspect the application logs without touching the database.*

- **Acceptance criteria:**
  - `/system-logs` page with level filters, search and exception details;
  - Selective deletion of logs.

### US-12 — Resume previous work
*As a returning user, I want to reopen conversations and not lose evaluation drafts.*

- **Acceptance criteria:**
  - Conversation history with JSON export/import;
  - Cockpit drafts stored in the browser;
  - Local data in `cloud_arena.db`.

---

## 3. Use Cases

### UC-01 — Run an A/B comparison (main flow)

| Field | Description |
|---|---|
| **Actor** | User |
| **Pre-conditions** | OpenRouter and Gemini keys configured in `/settings-test` |
| **Trigger** | User opens `/chat` and sends a prompt |

**Main flow:**
1. User sends the prompt in Slot 1 (OpenRouter or Gemini).
2. The app measures and shows the answer as a stream.
3. User clicks **Compare**.
4. The app resends the same prompt to the other slot in a fresh context.
5. The app shows both answers side by side with performance metrics.
6. Both answers are stored under the same prompt.

**Alternative flows:**
- **A1 — Only one key configured:** chat works in one slot; A/B comparison is unavailable.
- **A2 — Provider error:** automatic fallbacks apply (US-10).

**Post-conditions:** one prompt with two answers ready to evaluate.

---

### UC-02 — Evaluate a prompt with two external judges

| Field | Description |
|---|---|
| **Actor** | User |
| **Pre-conditions** | Prompt with answers from two models; two external chats open in the browser |
| **Trigger** | User opens `/avaliacao` or clicks **Evaluate** on an answer |

**Main flow:**
1. The app shows the 2×2 matrix and the pending verdicts queue.
2. User copies the audit prompt from a cell.
3. Pastes it into the matching external judge and submits.
4. Copies the judge's full reply and pastes it into the cockpit.
5. The app parses the 12 scores, Global, feedback and recommendation; applies the language guard.
6. User reviews the recalculated score and clicks **Save and next**.
7. The app stores the verdict with judge name, origin and timestamp, and advances to the next pending cell.

**Alternative flows:**
- **A1 — Incomplete verdict:** the app warns about missing metrics; the user pastes again or saves as plain feedback.
- **A2 — Text without markers:** can be saved as plain feedback.
- **A3 — App closed midway:** drafts remain in the browser and are resumed on the next visit.

**Post-conditions:** verdict persisted in `Respostas`; the panel updates score, recommendation and judge divergence.

---

### UC-03 — Analyse results and pick the model

| Field | Description |
|---|---|
| **Actor** | Decision-maker |
| **Pre-conditions** | Saved evaluations exist |
| **Trigger** | User opens `/benchmark-evaluations` or `/dashboard` |

**Main flow:**
1. In **Benchmarks**, the user browses the grid (search/filters) or the **Topics** tab.
2. Runs **local analysis** for conclusions and recommendations.
3. Checks the **Dashboard**: best model, head-to-head, combined radar, score timeline and ranking table.
4. Exports Excel/PDF if needed to share.

**Alternative flows:**
- **A1 — Insufficient data:** indicators show as n/d or empty; the app suggests completing pending evaluations.

**Post-conditions:** the user has a data-driven decision and, optionally, an exported report.

---

### UC-04 — Configure the app for the first time

| Field | Description |
|---|---|
| **Actor** | User |
| **Pre-conditions** | App running locally; free OpenRouter and Gemini keys |
| **Trigger** | First visit to `/settings-test` |

**Main flow:**
1. User pastes the Gemini and OpenRouter keys.
2. Chooses the OpenRouter chat model and the Gemini model.
3. Sets the external judge names (labels only).
4. Saves; choices are stored in `Configuracoes` (SQLite).

**Alternative flows:**
- **A1 — No keys:** chat does not work; there is no automatic evaluation anyway (judges are external).

---

### UC-05 — Manage history and data

| Field | Description |
|---|---|
| **Actor** | User |
| **Pre-conditions** | Conversations/benchmarks exist |
| **Trigger** | **History** panel or deletion actions |

**Main flow:**
1. User opens History and picks **Conversations** or **Benchmarks**.
2. Reopens a conversation or exports/imports conversations as JSON.
3. In Benchmarks, can delete individual, filtered, pending/evaluated or all records.

**Post-conditions:** local data updated in `cloud_arena.db`.

---

## 4. Overall flow (summary)

```mermaid
flowchart LR
    A[Get free keys] --> B[Configure /settings-test]
    B --> C[Send prompt in Chat]
    C --> D[Compare: 2 answers on the same prompt]
    D --> E[Evaluate in cockpit: 2 judges]
    E --> F[Benchmarks / Topics / Dashboard]
    F --> G{Decision or share}
    G -->|Export| H[Excel / PDF]
    G -->|Continue| C
```

---

## 5. Non-functional requirements visible to the user

| Requirement | How it shows up |
|---|---|
| **Zero cost** | Chat on free tiers; judges on free chats; no GPU |
| **Privacy/locality** | Local SQLite; no accounts, telemetry or multi-user |
| **Reproducibility** | Fixed template, weights and `[CRITICAL CONTEXT]` |
| **Transparency** | Resolved model, judge origin, name snapshot, documented limits |
| **Resilience** | Fallbacks, reasoning auto-retry, browser drafts, logs |
| **Accessibility/language** | PT/EN UI and documents; responsive layout |
