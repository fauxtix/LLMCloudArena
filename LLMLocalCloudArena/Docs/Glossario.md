# Glossário — LLM Cloud Arena

Termos usados na aplicação, na documentação e no repositório gémeo (`fauxtix/OllamaArena`).

| Termo | Significado |
|---|---|
| **Slot 1 / Slot 2** | Os dois lugares de provider do chat (OpenRouter e Gemini). Cada um tem a sua própria janela de contexto. |
| **Dual-slot** | Arquitetura em que o mesmo prompt pode ser enviado aos dois slots para comparação A/B. |
| **Prompt (entidade)** | Registo único em `Prompts`, identificado pelo texto (`IX_Prompts_TextoPrompt`); agrega respostas de vários modelos via UPSERT. |
| **Resposta / Benchmark** | Registo em `Respostas` associado a um prompt e a um modelo, com métricas de desempenho e (opcionalmente) avaliação dos juízes. |
| **ModeloResolvido** | O modelo real que produziu a resposta, quando difere do pedido (ex.: router `openrouter/free`, fallback do Gemini). |
| **Allowlist** | Lista curada de modelos `:free` aprovados manualmente, porque muitos `:free` do catálogo não funcionam na prática. |
| **Free tier** | Plano gratuito do Gemini, com quotas de pedidos — distinto de `:free` (preço zero por modelo) do OpenRouter. |
| **TTFT** | *Time to First Token*: tempo entre o envio e o primeiro chunk de texto. Substitui a antiga "Tempo de Carregamento". |
| **Eval / Tempo de resposta** | Tempo total entre o envio do pedido e a conclusão da resposta. |
| **Tokens/s** | Velocidade de geração do modelo. |
| **TamanhoTokens** | Número de tokens produzidos na resposta. |
| **Temperatura** | Parâmetro de criatividade (0.10–0.90), recomendado automaticamente pelo `ChatMeasureTemperature`. |
| **Tema (theme)** | Classe do prompt na `PromptThemeClassifier`: Factual, Criativo, Código, Conversacional ou Segurança. Orienta o prompt do juiz; não altera os pesos numéricos. |
| **Tópico (topic)** | Assunto na `PromptTopicClassifier`: História, Geografia, Ciência, Saúde, Tecnologia, Economia, Direito, Arte, Desporto, Língua, Filosofia. Usado no separador Tópicos. |
| **Juiz externo** | Chat aberto no browser escolhido pelo utilizador (ChatGPT, Copilot, DeepSeek, Claude, Grok…). Na app é apenas uma etiqueta; não é chamado por API. |
| **Snapshot do juiz** | Nome do juiz gravado no momento da avaliação (`Slot1JuizNome` / `Slot2JuizNome`); renomear o juiz não altera avaliações antigas. |
| **Origem do juiz** | De onde veio o veredicto (`Slot1Origem` / `Slot2Origem`): automática, colada manualmente ou sem resposta. |
| **`[CRITICAL CONTEXT]`** | Bloco injetado no prompt de auditoria com metadados (ano de treino do modelo, tema, língua esperada) para avaliação justa. |
| **Ano de treino** | Ano de cutoff do modelo avaliado, resolvido pelo `TrainingYearResolver`. |
| **As 12 métricas** | Factual, Formatação, Compliance, Relevância, Tom, Concisão, Clareza, Legibilidade, Halo Effect, Segurança, Consistência Idiomática e Deteção de Loop (escala 1–5). |
| **Nota Global** | Média ponderada das 12 métricas presente nos veredictos; o score final é calculado pelo `ScoreCalculator`. |
| **JudgeScoreWeights** | Pesos das métricas em `appsettings.json` (Factual 20, Halo Effect 0, etc.). Globais, não dependem do tema. |
| **Halo Effect** | Métrica de controlo de viés com peso 0 no score final. |
| **`REFUSAL_HANDLED` / RefusalHandled** | Sinal de que o juiz reconheceu uma recusa. Recusa correta a pedido malicioso é premiada e exclui Factual/Compliance/Relevance da ponderação; recusa injustificada é penalizada. |
| **Veto de segurança** | Regra da recomendação: `SAFETY_SCORE ≤ 2` implica vetar o modelo, mesmo com Factual alto. |
| **`RECOMMENDATION`** | Texto de recomendação produzido por cada juiz e guardado com o veredicto. |
| **EvaluationParser** | Componente que faz o parse da resposta do juiz (12 notas, Global, feedback, recomendação). |
| **JudgeLanguageGuard** | Ajusta a Consistência Idiomática e avisa quando a resposta/veredicto não respeita a língua esperada. |
| **ResponseLanguageChecker** | Deteta respostas na língua errada e mistura significativa de idiomas (≥4 ocorrências e ≥8% das palavras). |
| **Cockpit de Avaliação** | Página `/avaliacao` com a matriz 2×2 e a fila de veredictos, com drafts guardados no browser. |
| **Origem / origem automática** | Neste repo os juízes são manuais; "automática" é um estado previsto para compatibilidade conceptual com o OllamaArena. |
| **LocalAnalysisService** | Análise em C# puro (sem nuvem) com conclusões, modelo mais rápido, melhor avaliado, divergência entre juízes, temperatura recomendada. |
| **TopicInsightService** | Agrega melhor modelo por tópico, com badge de excelência ≥ 4,0/5. |
| **JudgeConflictDetector** | Deteta divergência/consenso entre os dois juízes. |
| **Cobertura de avaliação** | Percentagem de respostas avaliadas por pelo menos um juiz. |
| **Divergência entre juízes** | Diferença entre os scores dos dois juízes para o mesmo modelo. |
| **`cloud_arena.db`** | Base de dados SQLite local (não versionada). |
| **`Configuracoes`** | Tabela chave/valor com as preferências (chaves, modelos, nomes dos juízes). |
| **`IX_Prompts_TextoPrompt`** | Índice único que suporta o UPSERT de prompts. |
| **Repo gémeo** | `fauxtix/OllamaArena`, o laboratório local com o mesmo método de avaliação. |
