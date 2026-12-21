# Funcionalidades — LLM Cloud Arena

Documentação técnica de referência da aplicação. Para a visão de produto (com capturas e fluxo de utilizador), ver o [`README.md`](../../README.md) e a apresentação [`LLM_Cloud_Arena_Apresentacao.pptx`](../Screenshots/LLM_Cloud_Arena_Apresentacao.pptx).

> Este documento segue o modelo do repositório gémeo **`fauxtix/OllamaArena`** (`OllamaArena/Docs/Funcionalidades.md`). Onde lá está o Ollama local, aqui estão os providers cloud gratuitos (OpenRouter e Gemini).

## 1. Visão geral

- **Stack:** ASP.NET Core .NET 10, Blazor Server (Interactive Server), FluentUI Blazor v4.14.2, SQLite + Dapper, Serilog (console + sink SQLite), Markdig, Chart.js, ClosedXML/QuestPDF para exportações.
- **Providers de chat:** OpenRouter (`:free` da allowlist) e Google Gemini (free tier), em dois slots independentes.
- **Juízes:** dois chats externos escolhidos pelo utilizador (apenas etiqueta de interface; a app não os chama). A avaliação é assistida por clipboard + parser.
- **Dados:** 100% locais em `cloud_arena.db` (SQLite), criada no primeiro arranque e não versionada.
- **Idiomas:** PT/EN (interface e documentos de guia), selector no cabeçalho.

## 2. Páginas e rotas

| Menu / Rota | Ficheiro | Papel |
|---|---|---|
| `/` (Home) | `Components/Pages/Home.razor` | Página de boas-vindas com imagem hero localizada. |
| `/chat` | `Chat.razor` | Chat dual-slot com streaming, comparação A/B, histórico, temperatura automática, reasoning, barra de contexto. |
| `/avaliacao` | `EvaluationCockpit.razor` | Cockpit de avaliação: matriz 2×2 (modelo × juiz), fila de veredictos pendentes, colagem e parse do veredicto, draft no browser. |
| `/benchmark-evaluations` | `BenchmarkEvaluations.razor` | Separadores Avaliações/Tópicos, exportação Excel/PDF, análise local, eliminação seletiva. |
| `/benchmarks` | `BenchmarkEvaluation.razor` | Vista por pergunta: respostas dos modelos, gráficos de desempenho, radares por slot de juiz, comparação lado a lado. |
| `/dashboard` | `Dashboard.razor` | 5 cartões de resumo, confronto direto, radar combinado, desempenho por modelo, evolução do score, tabela classificativa. |
| `/modelos-cloud` | `ModelosCloud.razor` | Catálogo OpenRouter filtrado (gratuitos + allowlist) com índices Artificial Analysis. |
| `/edit-prompts` | `EditPromptFiles.razor` | Editor dos ficheiros `.txt`/`.md` da pasta `Prompts/`. |
| `/system-logs` | `SystemLogs.razor` | Visualização/filtro/pesquisa/limpeza dos logs Serilog guardados em SQLite. |
| `/settings-test` | `SettingsTest.razor` | Definições: modelo OpenRouter, chaves Gemini/OpenRouter, providers, modelo Gemini, nomes dos juízes externos. |
| `/comparar-modelos` | `ComoCompararModelos.razor` | Guia de metodologia (Markdown localizado, só leitura). |
| `/plano-de-testes` | `TestPlan.razor` | Plano de testes com 15 casos (Markdown localizado, só leitura). |
| 404 | `NotFound.razor` | Página de rota inexistente. |

## 3. Serviços e helpers

### Serviços (`LLMLocalCloudArena/Services`)

| Ficheiro | Responsabilidade |
|---|---|
| `CloudChatServiceFactory.cs` | Cria o cliente do provider (OpenRouter/Gemini) para o slot pedido. |
| `Services/Implementations/Services/*` | `OpenRouterCatalogService`, `GeminiCatalogService`, `EvaluationCockpitService`, `LocalAnalysisService`, `TopicInsightService`, `JudgeNameService`, `DatabaseSchemaInitializer`, `DapperContext`. |
| `ChatComposerService.cs` | Montagem do payload de chat (mensagens, temperatura, reasoning). |
| `ChatMeasureTemperature.cs` | Análise lexical PT/EN (757 linhas) que recomenda temperatura 0.10–0.90. |
| `PromptFilesService.cs` | Leitura/escrita dos ficheiros de `Prompts/`. |
| `MarkdownRenderer.cs` | Renderização Markdown via Markdig. |
| Repositórios (`*Repository.cs`) | Acesso SQLite via Dapper: `BenchmarkRepository`, `ConversationRepository`, `SettingsRepository`, `LogRepository`. |

### Helpers (`LLMLocalCloudArena/Services/Helpers`)

| Helper | Função |
|---|---|
| `ScoreCalculator.cs` | Ponderação das 12 métricas (`JudgeScoreWeights`), regras de recusa e mínimo de 8/12 métricas. |
| `EvaluationParser.cs` | Parse da resposta do juiz (12 notas, Global, feedback, RECOMMENDATION). |
| `JudgeLanguageGuard.cs` / `JudgeOriginResolver.cs` | Guarda de língua do veredicto e origem do juiz. |
| `PromptThemeClassifier.cs` / `PromptTopicClassifier.cs` | Classificação de tema e tópico do prompt. |
| `TargetLanguageResolver.cs` / `ResponseLanguageChecker.cs` | Língua esperada e deteção de respostas noutra língua (ou mistura). |
| `TrainingYearResolver.cs` | Ano de treino do modelo avaliado para o `[CRITICAL CONTEXT]`. |
| `ModeloResolvidoResolver.cs` | Extrai o modelo real que serviu a resposta (fallback/router). |
| `OpenRouterHelper.cs` | Regras do catálogo/allowlist OpenRouter. |
| `GeminiModelInfoEnricher.cs` | Enriquecimento de metadados do catálogo Gemini. |
| `JudgeConflictDetector.cs` | Deteção de divergência/consenso entre juízes. |
| `ChatChunkParser.cs` / `CloudRequestBodyBuilder.cs` / `ContextWindowResolver.cs` | Parsing SSE, construção de pedidos e janela de contexto. |
| `ReadmeService.cs` | Leitura do README para o diálogo no cabeçalho. |

## 4. Base de dados

Schema em [`schema.sql`](./schema.sql): 6 tabelas — `Prompts`, `Respostas`, `Conversas`, `ConversaMensagens`, `Configuracoes`, `Logs`. O índice único `IX_Prompts_TextoPrompt` suporta o UPSERT de prompts; `DatabaseSchemaInitializer` faz ainda migrações idempotentes de colunas em falta.

## 5. Configuração

- **Definições (`/settings-test`):** chaves Gemini/OpenRouter, modelo de chat OpenRouter, modelo Gemini e toggle `Usar apenas 'gemini-flash-latest'`, nomes dos juízes externos. Gravado em `Configuracoes` (SQLite); sobrepõe-se a ficheiros de configuração.
- **`appsettings.json`:** secções `JudgeScoreWeights`, `Serilog`, `CloudChat`, `ConnectionStrings`.
- **`appsettings.Local.json`** (não versionado, `reloadOnChange`): overrides locais, ex. `Security:EnableHttpsRedirection`, `ApiKeys:*`.
- **User-secrets (desenvolvimento):** `ApiKeys:Gemini`, `ApiKeys:OpenRouter`.

## 6. Deploy (IIS) e CI/CD

- `.github/workflows/build.yml` — `dotnet restore/build --configuration Release` + `dotnet test` em push/PR para `main`/`master`.
- `.github/workflows/deploy-iis.yml` — **manual (`workflow_dispatch`)**, corre num **self-hosted runner** registado na máquina do autor. Noutras máquinas basta `dotnet watch run`; o workflow pode ser ignorado. Publica em `C:\inetpub\wwwroot\LLMLocalCloudArena` (porta 4550 por defeito), preserva `cloud_arena.db*` e `appsettings.Local.json`, valida/repara `web.config` e faz smoke test HTTP.

## 7. Testes

`LLMLocalCloudArena.Tests` cobre helpers, serviços, propriedades calculadas dos modelos e integração SQLite (ver secção "Testes" do README). Executar com:

```powershell
dotnet test LLMLocalCloudArena.Tests/LLMLocalCloudArena.Tests.csproj
```
