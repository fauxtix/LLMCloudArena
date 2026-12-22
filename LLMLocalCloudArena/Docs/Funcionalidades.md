# Funcionalidades — LLM Cloud Arena

> **TL;DR (EN):** Technical reference for LLM Cloud Arena: ASP.NET Core .NET 10 + Blazor Server + FluentUI Blazor, SQLite + Dapper, two free cloud chat providers (OpenRouter `:free` allowlist and Google Gemini free tier) in independent slots, and two external manual judges whose verdicts are pasted into an evaluation cockpit and parsed into 12 weighted quality metrics. Covers pages/routes, services and helpers, database schema, configuration, IIS deploy/CI-CD, tests and per-page details. The `README.md` is the product overview; see sections below for implementation details.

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
| `/ajuda` | `Ajuda.razor` | **Guia do Utilizador** e **FAQ** integrados (Markdown localizado PT/EN, só leitura). |
| `/comparar-modelos` | `ComoCompararModelos.razor` | Guia de metodologia (Markdown localizado, só leitura). |
| `/plano-de-testes` | `TestPlan.razor` | Plano de testes com 15 casos (Markdown localizado, só leitura). |
| 404 | `NotFound.razor` | Página de rota inexistente. |

## 3. Serviços e helpers

### Serviços (`LLMLocalCloudArena/Services`)

| Ficheiro | Responsabilidade |
|---|---|
| `CloudChatServiceFactory.cs` | Cria o cliente do provider (OpenRouter/Gemini) para o slot pedido e faz streaming SSE incremental. |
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
- `.github/workflows/deploy-iis.yml` — **manual (`workflow_dispatch`)**, corre num **self-hosted runner** registado na minha máquina. Noutras máquinas basta `dotnet watch run`; o workflow pode ser ignorado. Publica em `C:\inetpub\wwwroot\LLMLocalCloudArena` (porta 4550 por defeito), preserva `cloud_arena.db*` e `appsettings.Local.json`, valida/repara `web.config` e faz smoke test HTTP.

## 7. Testes

`LLMLocalCloudArena.Tests` cobre helpers, serviços, propriedades calculadas dos modelos e integração SQLite (ver secção "Testes" do README). Executar com:

```powershell
dotnet test LLMLocalCloudArena.Tests/LLMLocalCloudArena.Tests.csproj
```

## 8. Detalhe funcional por página

### Chat (`/chat`)
- Streaming SSE com Markdig; cada resposta mostra modelo, tempo, tokens, tokens/s, temperatura e reasoning (bloco colapsável quando ativo). Chunks sem alteração visual não disparam re-render e o scroll é limitado (~20 atualizações/s).
- **Repetir no outro slot** e **Comparar**: reenviam o último prompt ao outro provider num contexto novo; a comparação mostra as duas respostas lado a lado com acesso à avaliação.
- **Novo Chat**, **Cancelar**, barra de contexto (reserva de 25% + recorte progressivo), aviso de língua/ mistura de idiomas, **Histórico** com separadores **Conversas** e **Benchmarks**.
- Persistência automática: conversa + mensagens + benchmark; UPSERT do prompt por `TextoPrompt` (cria se não existir; chamadas repetidas não alteram `Descricao` nem `Temperatura`).

### Avaliação (`/avaliacao`)
- Matriz 2×2 (modelos × juízes) e fila de veredictos pendentes.
- **Copiar prompt** gera o prompt de auditoria com `[CRITICAL CONTEXT]`, tema, tópico e língua esperada.
- Colagem do veredicto: `EvaluationParser` extrai 12 notas, Global, feedback e `RECOMMENDATION`; `JudgeLanguageGuard` ajusta Consistência Idiomática; aviso de métricas em falta; guarda com snapshot do nome do juiz, origem e data/hora.
- Drafts persistem no browser (`localStorage`/JS interop).

### Benchmarks (`/benchmark-evaluations`)
- Separador **Avaliações** (grelha com pesquisa/filtros Todos/Por Avaliar/Avaliados) e separador **Tópicos** (`TopicInsightService`, badge ≥ 4,0/5, com a mesma fórmula de score do ranking incluindo a regra de recusa correta).
- Exportação Excel (uma worksheet por juiz), PDF por modelo, imagem de gráficos/radares; eliminação seletiva; análise local em diálogo inline (`LocalAnalysisService`).

### Qualidade e Métricas (`/benchmarks`)
- Vista por pergunta com respostas de todos os modelos, gráficos de desempenho (cartas `excel.js`, `pdf.js`, `graficos.js` em `wwwroot/js`) e radares por slot (escala 0–5).
- Edição manual detalhada do veredicto e comparação lado a lado.

### Dashboard (`/dashboard`)
- 5 cartões de resumo (Melhor Modelo, Cobertura, Total de Prompts, Mais rápido, Maior divergência), confronto direto, radar combinado, desempenho por modelo, evolução do score e tabela classificativa ordenável.

### Modelos Cloud (`/modelos-cloud`)
- Grelha filtrada por catálogo atual + pricing zero + allowlist; índices Artificial Analysis; pesquisa por nome; tratamento 403 "agentic" com avanço para o próximo modelo.

### Editar Prompts (`/edit-prompts`)
- Editor dos `.txt`/`.md` de `Prompts/`; gravar/cancelar; efeito na utilização seguinte.

### Páginas de leitura (`/ajuda`, `/comparar-modelos`, `/plano-de-testes`)
- Markdown localizado (PT/EN) renderizado por `MarkdownRenderer`; apenas leitura.
- **Ajuda** (`/ajuda`, botão no cabeçalho): separadores **Guia do Utilizador** e **FAQ**, carregados de `Docs/Guia_Utilizador*.md` e `Docs/FAQ*.md` via `PromptFilesService`; links relativos reescritos (FAQ/Guia trocam de separador via `?tab=faq`/`?tab=guide`, com interceção client-side para troca imediata; restantes documentos abrem no GitHub em novo separador).
- Tooltips contextuais no Dashboard (Cobertura, Divergência entre juízes) e na comparação do Chat (TTFT).

### Logs (`/system-logs`) e Definições (`/settings-test`)
- Logs: filtros por nível, pesquisa, detalhe com exceção, eliminação seletiva.
- Definições: chaves (mostradas apenas como definida/removida), modelo OpenRouter (radio buttons da allowlist + `openrouter/free`), modelo Gemini e toggle `Usar apenas 'gemini-flash-latest'`, nomes dos juízes externos; gravação em `Configuracoes`.

## 9. Persistência no browser e JS interop (`wwwroot/js/`)

| Ficheiro | Uso |
|---|---|
| `chat.js` / `conversations.js` | Estado de chat/conversas e drafts do cockpit no `localStorage` (ex.: chave `ollama_history` herdada do gémeo) |
| `clipboard.js` | Copiar prompt de auditoria para o clipboard |
| `scroll.js` / `viewport.js` | Scroll automático e adaptação a viewports |
| `excel.js` / `pdf.js` / `graficos.js` | Descarregamento de exports e imagens de gráficos |
| `markdown-anchors.js` | Navegação por âncoras em Markdown |
| `ajuda.js` | Interceção dos links FAQ/Guia dentro de `/ajuda` (troca de separador sem recarregar) |

Os dados principais (conversas, benchmarks, avaliações, configurações, logs) ficam em SQLite; o browser guarda apenas estado de UI/drafts.

## 10. Documentação relacionada

- [`Arquitetura.md`](./Arquitetura.md), [`schema.sql`](./schema.sql), [`Guia_Apresentacao.md`](./Guia_Apresentacao.md)
- [`Guia_Utilizador.md`](./Guia_Utilizador.md) + `.en.md`, [`CasosDeUso.md`](./CasosDeUso.md) + `.en.md`, [`FAQ.md`](./FAQ.md) + `.en.md`, [`Glossario.md`](./Glossario.md) + `.en.md`
- [`Paridade_OllamaArena.md`](./Paridade_OllamaArena.md) — relação com o repositório gémeo
- [`CONTRIBUTING.md`](../../CONTRIBUTING.md), [`CHANGELOG.md`](../../CHANGELOG.md), [`SECURITY.md`](../../SECURITY.md)
