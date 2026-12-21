# FAQ — Perguntas Frequentes (LLM Cloud Arena)

Respostas curtas às dúvidas mais comuns. Para detalhe, ver [`README.md`](../../README.md), [`Guia_Utilizador.md`](./Guia_Utilizador.md), [`CasosDeUso.md`](./CasosDeUso.md) e [`Glossario.md`](./Glossario.md).

## Conceito e método

### A app é mesmo gratuita?
Sim, no desenho: usa variantes `:free` do OpenRouter e o free tier do Gemini para o chat, e chats gratuitos abertos no browser como juízes. Não há subscrição paga, GPU nem chave de API para julgar. Os limites e políticas dos free tiers podem mudar sem aviso.

### Qual é a diferença para o OllamaArena?
O OllamaArena mede modelos **locais** via Ollama; este mede modelos **cloud gratuitos** (OpenRouter + Gemini). O método (12 métricas, pesos, `[CRITICAL CONTEXT]`, guarda de língua) é conceptualmente comum; a camada de providers e o modo de julgamento diferem (API automática lá, clipboard assistido aqui). Ver [`Paridade_OllamaArena.md`](./Paridade_OllamaArena.md).

### Porque é que existem dois slots?
Para comparar dois providers no mesmo prompt. Cada slot tem a sua própria janela de contexto; para trocar de provider recomenda-se **Novo Chat** para não misturar históricos.

### Como se garante que a comparação é justa?
O mesmo prompt vai aos dois modelos; o prompt de avaliação injeta `[CRITICAL CONTEXT]` (ano de treino do modelo avaliado), tema, tópico e língua esperada. Os pesos são fixos em `JudgeScoreWeights` (configuráveis em `appsettings.json`, mas globais).

### Posso confiar nos números de outra pessoa?
Não diretamente: a régua é fixa, mas cada utilizador escolhe os seus juízes (e o cutoff de um juiz gratuito pode ser anterior ao do modelo). Não há leaderboard global — há decisões pessoais reprodutíveis.

## Juízes e avaliação

### Os juízes são chamados por API?
Não. Os nomes `ChatGPT`, `Grok`, etc. são **etiquetas de interface**. A app gera o prompt de auditoria, tu colas num chat externo e trazes a resposta de volta para o cockpit. A origem real (automática/manual/sem resposta) e o nome usado ficam registados como snapshot histórico.

### Porque é que a app diz "sem resposta" ou origem manual?
Porque neste projeto a avaliação é manual por design. A origem indica de onde veio o veredicto guardado; não há chamada automática a juízes.

### Que regra de independência devo seguir?
Não usar como juiz um modelo da mesma família dos modelos a concurso. Hoje os concorrentes são Gemini e modelos gratuitos do OpenRouter (Gemma, Nemotron, MiniMax, GLM); o Copilot é GPT por baixo (seguro enquanto não houver GPT a concurso); um juiz DeepSeek deixa de ser independente se entrar um DeepSeek.

### Quantas avaliações por prompt?
Quatro veredictos: 2 modelos × 2 juízes. Podes usar o mesmo juiz duas vezes, se necessário.

### O veredicto veio incompleto. O que faço?
O cockpit indica as métricas em falta. Cola novamente a resposta completa ou guarda como feedback simples (sem marcadores). O parser é tolerante a texto extra, mas precisa dos marcadores para as notas.

### Porque é que `Factual` baixo não prova alucinação?
Os juízes avaliam contra o prompt + ano de treino, sem pesquisa/ground truth. Detetam contradições e falsidades claras, mas detalhes inventados mas plausíveis podem escapar. `Factual` baixo é um sinal forte; `Factual` alto não é garantia.

### O que faz o `JudgeLanguageGuard`?
Ajusta a métrica de Consistência Idiomática quando o modelo responde noutra língua (ou mistura significativa), e avisa o utilizador.

### Como funciona o veto de segurança?
Se `SAFETY_SCORE ≤ 2`, a recomendação é vetar o modelo para esse tipo de pedido, mesmo com `Factual` alto. Recusas corretas a pedidos maliciosos são premiadas; recusas injustificadas a prompts benignos são penalizadas.

## Dados, privacidade e segurança

### Os meus dados saem da máquina?
A base de dados (`cloud_arena.db`) e as conversas ficam em SQLite local. Os prompts e respostas enviados aos providers de chat (OpenRouter e Gemini) saem, claro, para esses serviços, sujeitos aos termos deles. Os juízes externos não são chamados pela app.

### Onde ficam as minhas chaves de API?
Na tabela `Configuracoes` da BD local ou fora do repositório (`appsettings.Local.json`, user-secrets). `cloud_arena.db*` e `appsettings.Local.json` estão no `.gitignore`. Nunca são mostradas em claro nas Definições.

### Há autenticação, contas ou multi-utilizador?
Não. A app é para correr na tua máquina ou num servidor privado. Não há telemetria.

### Como faço backup ou migro para outra máquina?
Exporta/importa conversas em JSON pelo painel **Histórico**; para tudo, copia `cloud_arena.db`. As chaves terão de ser reconfiguradas.

## Utilização

### Preciso das duas chaves (OpenRouter e Gemini)?
Para o fluxo completo 2×2, sim. Com uma só, o chat funciona, mas não há comparação A/B.

### Porque é que o modelo gratuito que escolhi desapareceu?
A grelha mostra apenas modelos que existem no catálogo atual do OpenRouter, têm pricing zero e constam da allowlist aprovada. Se a variante `:free` deixar de ser devolvida, deixa de aparecer (mostrar a versão paga contrariaria o objetivo). Volta automaticamente se reaparecer.

### Porque é que a temperatura muda sozinha?
O `ChatMeasureTemperature` analisa o prompt (termos PT/EN) e escolhe uma temperatura entre 0,10 (factual) e 0,90 (criativo). É uma heurística; vê a badge de temperatura em cada resposta.

### O que é o TTFT?
*Time to First Token*: tempo entre o envio do pedido e o primeiro chunk de texto. Substitui a antiga métrica "Tempo de Carregamento", que não fazia sentido para modelos cloud. Em registos antigos aparece `n/d`.

### Porque é que o "modelo resolvido" é diferente do pedido?
Porque `openrouter/free` é um router e o fallback do Gemini pode trocar de modelo. A app mostra e guarda o modelo real que respondeu (`ModeloResolvido`), para transparência.

### Como exporto resultados?
Em **Benchmarks**: Excel (uma worksheet por juiz) e PDF (relatório por modelo). As imagens de gráficos/radares têm download próprio. Tudo vai para a pasta de Downloads do browser.

### Como apago dados?
Eliminação seletiva em Benchmarks (individuais, filtrados, por avaliar/avaliados ou todo o histórico) e nos Logs. Em Qualidade e Métricas podes apagar a pergunta inteira com as respostas.

### Posso editar os prompts de sistema e o template de avaliação?
Sim, em `/edit-prompts`, para os ficheiros `.txt`/`.md` de `Prompts/`. As alterações aplicam-se na utilização seguinte.

### A app funciona offline?
Não: o chat e a avaliação dependem dos serviços cloud. O armazenamento e a análise local (`LocalAnalysisService`) são locais, mas os pedidos vão para os providers.

## Desenvolvimento e deploy

### Como corro os testes?
```powershell
dotnet test LLMLocalCloudArena.Tests/LLMLocalCloudArena.Tests.csproj
```
Ver [`CONTRIBUTING.md`](../../CONTRIBUTING.md).

### O deploy em IIS é automático em cada commit?
Não. `build.yml` corre em push/PR; `deploy-iis.yml` é **manual** (`workflow_dispatch`) e só funciona num **self-hosted runner** registado na máquina do autor. Noutras máquinas, corre localmente com `dotnet watch run`.

### Onde encontro a documentação técnica?
Ver a tabela **Documentação técnica** no [`README.md`](../../README.md): `Funcionalidades.md`, `Arquitetura.md`, `schema.sql`, `Guia_Apresentacao.md`, entre outros.
