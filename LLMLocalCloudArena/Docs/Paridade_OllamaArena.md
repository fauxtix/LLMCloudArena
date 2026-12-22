# Paridade com o repositório gémeo OllamaArena

> **TL;DR (EN):** Comparison between LLM Cloud Arena and its twin repo `fauxtix/OllamaArena`. Both are parallel data-driven labs sharing the same evaluation method (12 metrics, weights, `[CRITICAL CONTEXT]`, language guard, `ScoreCalculator`), but cloud vs. local: here models are free cloud models (OpenRouter `:free` allowlist + Gemini free tier) judged manually by external chats pasted into the cockpit, with no hardware needed. The doc lists shared features, what is exclusive to each repo (e.g. dual-slot chat/Compare/evaluation cockpit here; local model management/automated API judging there), deliberate methodological differences, equivalent documentation files and a short backlog.

Este documento mapeia o que é **comum**, **exclusivo de cada lado** e **deliberadamente diferente** entre o **LLM Cloud Arena** (este repo) e o **OllamaArena** (`fauxtix/OllamaArena`).

> Os dois projetos não são um fork um do outro: partilham a filosofia de engenharia orientada a dados e o método de avaliação (12 métricas, pesos, `[CRITICAL CONTEXT]`, guarda de língua, `ScoreCalculator`), mas aplicam-no a mundos diferentes — modelos cloud gratuitos vs. modelos locais via Ollama.

## 1. Comparação de alto nível

| Dimensão | OllamaArena | LLM Cloud Arena |
|---|---|---|
| **Modelos avaliados** | Ollama local (`localhost:11434`) | OpenRouter `:free` (allowlist) + Gemini free tier |
| **Hardware** | GPU/CPU do utilizador; cálculo de VRAM | Nenhum; só browser + chaves gratuitas |
| **Juízes** | Gemini e OpenRouter por API (automático, temperatura 0) | Dois chats externos à escolha, colados no cockpit (manual assistido) |
| **Independência do juiz** | Garantida por desenho (dois serviços de API) | Regra humana documentada (não usar a mesma família) |
| **Métricas de desempenho** | T/s, tempo de resposta, tempo de carregamento, tokens | T/s, tempo de resposta, **TTFT**, tokens |
| **Edição de prompts** | `Prompts/*` (system, evaluation, analysis, translation) | `Prompts/*` (system, evaluation template) |
| **Tradução de feedback** | Sim, cadeia OpenRouter → Gemini → Ollama | Não (fora do âmbito; feedback fica como colado) |
| **Exportações** | Excel, PDF | Excel (uma worksheet por juiz), PDF |
| **Deploy** | IIS (self-hosted runner, manual) | IIS (self-hosted runner, manual) |
| **Base de dados** | `ollama_benchmark.db` (7 tabelas, inclui `ModelosJuiz`) | `cloud_arena.db` (6 tabelas) |

## 2. Funcionalidades comuns (conceptualmente partilhadas)

| Funcionalidade | Onde vive em cada repo |
|---|---|
| Chat em streaming com temperatura automática | `Chat.razor` + `ChatMeasureTemperature` em ambos |
| Benchmark automático por resposta | `Respostas`/`Prompts` (UPSERT) em ambos |
| 12 métricas e pesos | `ScoreCalculator` + `JudgeScoreWeights` em ambos |
| `[CRITICAL CONTEXT]` com ano de treino | `TrainingYearResolver` + template de avaliação |
| Classificação de tema | `PromptThemeClassifier` em ambos |
| Guarda de língua do juiz | `JudgeLanguageGuard` em ambos |
| Deteção de mistura de idiomas | `ResponseLanguageChecker` em ambos |
| Dashboard (cartões, ranking, evolução, radar) | `Dashboard.razor` em ambos |
| Análise local | `LocalAnalysisService` em ambos |
| Guia "Como comparar modelos" em `/comparar-modelos` | `ComoCompararModelos/` + página em ambos |
| Plano de testes em `/plano-de-testes` | `PlanoDeTestes/` + página em ambos |
| Histórico com exportar/importar JSON | `HistoryPanel` / repositório em ambos |
| Logs em SQLite (Serilog) | `SystemLogs.razor` em ambos |
| CI (build + test) em Ubuntu | `.github/workflows/build.yml` em ambos |
| Deploy manual IIS com self-hosted runner | `.github/workflows/deploy-iis.yml` em ambos |

## 3. Exclusivo do OllamaArena

- Gestão de modelos locais (`/modelos-ollama`): tamanho em disco, quantização, família, ano de treino, VRAM compatível.
- Compatibilidade gráfica em tempo real e aviso de VRAM.
- Avaliação automática por API com progresso, intervalo mínimo (`AutomatedJudge:MinIntervalSeconds`), origem automática e fallback `openrouter/free`.
- Botão "Traduzir Feedback" com cadeia de tradução e pré-visualização.
- Temperatura fixa em 0 para os juízes por API.
- `OllamaAsAJudge.pptx` (deck conceptual) e `ModelosJuiz` na BD.
- Apresentações adicionais: `OllamaArena_IA.pptx` + `AI_Generated/` + `Docs/Prompts/` (briefs de ilustrações), `Docs/Funcionalidades.pptx`, `Guia_Comparar_Modelos.pptx`.
- Página própria `/settings` (vs. `/settings-test` aqui).

## 4. Exclusivo do LLM Cloud Arena

- Dual-slot OpenRouter/Gemini com **Comparar** e **Repetir no outro slot**.
- Cockpit de avaliação 2×2 (`/avaliacao`) com colagem de veredictos e drafts no browser.
- Parser de veredictos colados (`EvaluationParser`) e validação de métricas em falta.
- Fallbacks específicos: `openrouter/free`, 403 "agentic", ciclos Gemini 404/429/503, auto-retry de reasoning (400).
- Catálogo `/modelos-cloud` filtrado por allowlist + índices Artificial Analysis.
- Classificação de **tópico** (`PromptTopicClassifier`) e separador **Tópicos** (`TopicInsightService`).
- `ModeloResolvido` visível e persistido.
- Nota explícita de limites do método (cutoff do juiz, free tiers, `Factual` ≠ ground truth).

## 5. Diferenças deliberadas no método de avaliação

| Aspeto | OllamaArena | LLM Cloud Arena | Porquê |
|---|---|---|---|
| Quem chama os juízes | A app, via API | O utilizador, no browser | Custo zero sem chaves; independência e simplicidade |
| Determinismo do juiz | Temperatura 0 | Depende do chat externo | Limitação assumida e documentada nos limites |
| Origem do veredicto | Automática/manual/sem resposta | Manual/sem resposta (automática prevista) | Coerência de schema entre projetos |
| Contexto de comparação | Um modelo por conversa; Novo Chat para trocar | Dois slots no mesmo prompt | Facilitar o A/B cloud sem repetir copy/paste |
| Métrica de arranque | Tempo de carregamento do modelo | TTFT | Não existe carregamento local na nuvem |

## 6. Documentação equivalente

| Tema | OllamaArena | LLM Cloud Arena |
|---|---|---|
| README PT/EN | `README.md`, `README.en.md` | `README.md`, `README.en.md` |
| Documentação técnica | `Docs/Funcionalidades.md` (muito extenso) | `Docs/Funcionalidades.md` + `Docs/Arquitetura.md` |
| Schema de referência | `Docs/schema.sql` | `Docs/schema.sql` |
| Guia da apresentação | `Docs/Guia_Apresentacao.md` | `Docs/Guia_Apresentacao.md` |
| Script de apresentação | `Screenshots/gerar_apresentacao.ps1` (+ variantes IA/docs) | `Screenshots/gerar_apresentacao.ps1` |
| Guia de comparação | `ComoCompararModelos/` | `ComoCompararModelos/` |
| Plano de testes | `PlanoDeTestes/` | `PlanoDeTestes/` |
| Guia do utilizador | — | `Docs/Guia_Utilizador.md` + `.en.md` |
| Casos de uso / user stories | — | `Docs/CasosDeUso.md` + `.en.md` |
| FAQ | — | `Docs/FAQ.md` + `.en.md` |
| Glossário | — | `Docs/Glossario.md` + `.en.md` |
| Paridade | — | `Docs/Paridade_OllamaArena.md` (este) |

> **Nota:** a documentação de `Funcionalidades.md` do OllamaArena é bastante mais extensa (~91 KB) do que a equivalente inicial deste repo; este documento e o `Arquitetura.md` compensam com foco nos fluxos e no método.

## 7. O que pode fazer sentido trazer do gémeo (backlog)

1. Alargar `Funcionalidades.md` com inventário de componentes/diálogos e detalhe de endpoints (nível do OllamaArena).
2. Script `gerar_funcionalidades.ps1` para gerar `Docs/Funcionalidades.pptx` a partir do Markdown.
3. Relatório de análise/revisão técnica (`Docs/Relatorio_Analise.md` / `code-review.md`).
4. Página de ajuda/onboarding dentro da app (ex.: `/guia-utilizador` a renderizar o guia já existente, seguindo o padrão de `/comparar-modelos`).
5. Tradução de feedback (não é prioritário neste repo, dado que os juízes são externos e o feedback já vem no idioma do chat escolhido).
