# Arquitetura — LLM Cloud Arena

> **TL;DR (EN):** High-level architecture of LLM Cloud Arena: a Blazor Server UI talks to OpenRouter and Gemini through `CloudChatServiceFactory` (SSE streaming, context-window trimming, automatic temperature, resolved-model tracking). Evaluation is manual-assisted — the cockpit builds an audit prompt (`[CRITICAL CONTEXT]` with training year, theme, topic and expected language), the user pastes the external judge's verdict back, and `EvaluationParser` → `JudgeLanguageGuard` → `ScoreCalculator` produce the scores. Results are stored in local SQLite (`cloud_arena.db`) and processed locally (`LocalAnalysisService`, `TopicInsightService`) with Excel/PDF exports. Also summarises provider fallbacks, data persistence and the relationship with the twin OllamaArena repo.

Complementa [`Funcionalidades.md`](./Funcionalidades.md) e o README. O objetivo é explicar **como as peças encaixam**, sobretudo para quem chega do repositório gémeo **`fauxtix/OllamaArena`**.

## 1. Visão de alto nível

```
Browser (Blazor Server / FluentUI)
        │
        ├── Chat (/chat) ──► CloudChatServiceFactory ──► OpenRouter (Slot 1) / Gemini (Slot 2)
        │                        │  SSE streaming
        │                        ├── ContextWindowResolver (reserva 25% + recorte progressivo)
        │                        ├── ChatMeasureTemperature (temperatura automática)
        │                        └── ModeloResolvidoResolver (modelo real servido)
        │
        ├── Avaliação (/avaliacao) ──► EvaluationCockpitService
        │        │  gera prompt (PromptTemplates + tema + língua + ano de treino)
        │        │  utilizador cola no juiz externo; cola resposta no cockpit
        │        └── EvaluationParser ─► JudgeLanguageGuard ─► ScoreCalculator
        │
        ├── Benchmarks / Dashboard ──► Repositórios Dapper ──► SQLite (cloud_arena.db)
        │        ├── LocalAnalysisService (C# puro, sem nuvem)
        │        └── TopicInsightService / JudgeConflictDetector
        │
        └── Logs (/system-logs) ◄── Serilog SQLite sink
```

## 2. Fluxo de chat e medição

1. `Chat.razor` envia o prompt ao provider do slot ativo através de `CloudChatServiceFactory`.
2. Antes do envio, `CloudChatServiceFactory`/`ChatComposerService` calculam a temperatura (`ChatMeasureTemperature`), cortam o histórico conforme a janela (`ContextWindowResolver`) e ativam reasoning quando o toggle o pede.
3. A resposta chega em **SSE**; `ChatChunkParser` extrai texto, reasoning e contagem de tokens. Medem-se **TTFT**, tempo total (`TempoProcessamento`/`TempoPuroMs`), `TokensPorSegundo` e `TamanhoTokens`.
4. `ModeloResolvidoResolver` guarda o modelo real que respondeu (ex.: `openrouter/free` reencaminhado ou fallback Gemini).
5. A resposta é persistida como benchmark (`Respostas` + UPSERT em `Prompts` por `TextoPrompt`), com resumo automático da conversa.

### Fallbacks por provider

| Situação | OpenRouter | Gemini |
|---|---|---|
| 404 / modelo indisponível | fallback único para `openrouter/free` | ciclo por modelos alternativos (`gemini-2.5-flash`, `gemini-2.5-flash-lite`) |
| 403 "agentic harness" | toast + próximo modelo da lista de fallback | — |
| 429/503 transitório | — | ciclo por modelos alternativos |
| 400 com "reasoning"/"thinking" | repete o pedido com reasoning desativado e avisa o utilizador | idem (`thinkingConfig`) |

## 3. Fluxo de avaliação

1. O cockpit (`/avaliacao`) mostra a matriz 2×2 (2 modelos × 2 juízes) e gere drafts no browser.
2. O prompt de auditoria é gerado a partir de `PromptTemplates/` + `Prompts/evaluation_prompt_template.txt`, injetando:
   - `[CRITICAL CONTEXT]` com o ano de treino do modelo avaliado (`TrainingYearResolver`);
   - tema (`PromptThemeClassifier`) e tópico (`PromptTopicClassifier`);
   - língua esperada (`TargetLanguageResolver`).
3. O utilizador cola o prompt num chat externo e traz a resposta de volta.
4. `EvaluationParser` extrai as 12 métricas, a nota Global, feedback e `RECOMMENDATION`.
5. `JudgeLanguageGuard` ajusta a Consistência Idiomática quando a língua do veredicto não bate com a esperada; `ScoreCalculator` valida o mínimo de 8/12 métricas, aplica pesos (`JudgeScoreWeights`), regras de recusa e veto de segurança; `JudgeOriginResolver` regista a origem.
6. `BenchmarkRepository` guarda o veredicto com snapshot do nome do juiz, origem, data/hora e `RefusalHandled`.

> **Nota:** neste repo os juízes são **externos e manuais por design**. No OllamaArena a avaliação é automática por API (Gemini/OpenRouter). O parser, as 12 métricas, o `[CRITICAL CONTEXT]` e o `ScoreCalculator` são conceptualmente partilhados entre os dois projetos.

## 4. Análise local e exportação

- `LocalAnalysisService` (C# puro) gera conclusões: modelo mais rápido, melhor avaliado, métricas mais fracas, consenso/divergência entre juízes, temperatura e tema recomendados.
- `TopicInsightService` agrega o melhor modelo por tópico (limiar de excelência ≥ 4,0/5).
- Exportação Excel com uma worksheet por juiz; PDF por modelo; gráficos/radares Chart.js com download de imagem.

## 5. Dados e persistência

- SQLite em `ContentRoot/cloud_arena.db`; schema em [`schema.sql`](./schema.sql), garantido por `DatabaseSchemaInitializer` (idempotente, com migrações de colunas).
- `Prompts.TextoPrompt` é único (`IX_Prompts_TextoPrompt`), permitindo agrupar respostas de vários modelos ao mesmo prompt.
- Segredos (chaves de API) vivem em `Configuracoes` ou fora do repositório (`appsettings.Local.json`, user-secrets). A BD e o `appsettings.Local.json` não são versionados.

## 6. Relação com o OllamaArena (repo gémeo)

| Aspeto | OllamaArena (local) | LLM Cloud Arena (cloud) |
|---|---|---|
| Modelos | Ollama local (`localhost:11434`) | OpenRouter `:free` + Gemini free tier |
| Juízes | Gemini e OpenRouter por API (automático, temp. 0) | Chats externos colados manualmente no cockpit |
| Metodologia | 12 métricas, pesos, `[CRITICAL CONTEXT]`, guarda de língua | Os mesmos conceitos, com classificação de tema/tópico e cockpit assistido |
| Métricas de desempenho | T/s, tempo de resposta, tempo de carregamento, tokens | T/s, tempo de resposta, **TTFT**, tokens |
| Deploy | Local / IIS com self-hosted runner | Cloud free tier / IIS com self-hosted runner |
| Documentos | `Docs/Funcionalidades.md`, `Guia_Apresentacao.md`, `schema.sql`, guias de comparação e plano de testes | Equivalentes em `LLMLocalCloudArena/Docs/` e `ComoCompararModelos/` / `PlanoDeTestes/` |

Ambos partilham a mesma filosofia de **engenharia orientada a dados** — não são um fork um do outro, mas dois laboratórios paralelos (local vs. cloud) com o mesmo método de avaliação.
