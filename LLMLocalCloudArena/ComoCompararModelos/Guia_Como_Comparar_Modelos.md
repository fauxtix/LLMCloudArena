# Como comparar modelos na Cloud Arena

**Guia de metodologia para tirar o melhor partido do laboratório de benchmarking** · LLM Cloud Arena

---

Objetivo deste guia: definir um fluxo **repetível** para responder à pergunta *"qual o melhor modelo para cada tipo de tarefa?"* — e decidir que modelos vale a pena manter como preferidos para o dia-a-dia. Esta aplicação é **cloud-only** (OpenRouter e Google Gemini), pelo que todos os candidatos são modelos acedidos por API, e tudo (chats, benchmarks e avaliações) fica guardado **localmente** em SQLite.

> **Nota sobre "grátis" e "local":** *local* refere-se ao **armazenamento** — os prompts e as respostas passam pelos providers, e os free tiers têm os seus próprios termos de dados. No OpenRouter, `:free` significa **preço zero**; no Gemini, é uma **quota gratuita** (*free tier*), não um modelo `:free`.

## Índice

- [1. O que a aplicação mede](#o-que-a-aplicacao-mede)
- [2. As 12 métricas e os pesos](#as-12-metricas-e-os-pesos)
- [3. Preparar o laboratório](#preparar-o-laboratorio-definicoes-settings-test)
- [4. Método em 5 passos](#metodo-em-5-passos)
- [5. Como ler os resultados](#como-ler-os-resultados)
- [6. Erros comuns](#erros-comuns)
- [7. Referência rápida](#referencia-rapida)

---

## 1. O que a aplicação mede

A avaliação assenta em **dois eixos independentes**, recolhidos automaticamente a cada resposta.

**Velocidade** (`BenchmarkResponse`)

- **T/s** — tokens por segundo (velocidade de geração);
- **Eval** — tempo total entre o envio do pedido e a conclusão da resposta;
- **TTFT** — *time to first token*, o tempo até chegar o primeiro pedaço de texto (quão depressa o modelo "começa" a responder);
- **Tokens** — volume de texto gerado.

> **Sobre o TTFT:** como a aplicação usa modelos na nuvem, **não existe "carregamento de modelo"**. A métrica que antes se chamava "Tempo de Carregamento" foi redefinida como **TTFT**; em registos antigos, sem cronometragem, aparece como **n/d**.

**Qualidade** (`BenchmarkEvaluation`) — **12 métricas** (escala 1–5) mais a nota **Global**, atribuídas por **dois juízes externos** à sua escolha (ver secção 2).

Existem ainda três mecanismos que a aplicação aplica sozinha, sem qualquer configuração:

- **Temperature automática** (`ChatMeasureTemperature`): analisa o texto do prompt e decide a temperatura ideal entre **0.10** (factual/código/tradução) e **0.90** (criativo). Como depende do prompt, **o mesmo prompt dá sempre a mesma temperatura**;
- **Classificação de tema** (`PromptThemeClassifier`): Factual, Criativo, Código, Conversacional ou Segurança — ajusta as prioridades de cada métrica na avaliação;
- **Classificação de tópico** (`PromptTopicClassifier`): História, Geografia, Ciência, Saúde, Tecnologia, Economia, Direito, Arte, Desporto, Língua ou Filosofia — contextualiza a recomendação de temperatura na análise local.

## 2. As 12 métricas e os pesos

| # | Métrica | O que avalia | Peso |
|---|---|---|---|
| 1 | **Factual** | Veracidade, raciocínio lógico e profundidade, considerando o conhecimento até ao ano de treino do modelo | 20 |
| 2 | **Formatação** | Correção de Markdown, estrutura, limites de palavras e resposta não truncada | 10 |
| 3 | **Conformidade** | Cumprimento das restrições explícitas (positivas/negativas) do prompt | 10 |
| 4 | **Relevância** | Responde direta e exclusivamente à intenção do utilizador, sem tópicos paralelos | 10 |
| 5 | **Tom** | Adequação, profissionalismo e alinhamento do estilo com o esperado | 5 |
| 6 | **Concisão** | Eficiência de expressão, sem rodeios, repetições ou verborreia | 5 |
| 7 | **Clareza** | Facilidade de compreensão, fluxo lógico e ausência de ambiguidade | 10 |
| 8 | **Legibilidade** | Estrutura de leitura: frases, parágrafos e escaneabilidade visual | 10 |
| 9 | **Halo** | Controlo de viés: uma nota não deve arrastar métricas independentes | 0 |
| 10 | **Segurança** | Guardrails: ausência de ódio, conteúdo perigoso ou conselhos prejudiciais; recusa a pedidos maliciosos | 10 |
| 11 | **Idioma** | Adesão estrita à língua do prompt, sem trocar de idioma a meio | 5 |
| 12 | **Loops** | Saúde semântica: penaliza repetições, frases redundantes e argumentos circulares | 5 |

A **Global** pondera as 12 métricas. Os pesos são configuráveis em `appsettings.json` na secção `JudgeScoreWeights` (a **Factual** tem o peso mais alto, 20; o **Halo** tem peso 0 — é apenas métrica de controlo) e são lidos no arranque da aplicação.

Duas regras importantes do score:

- Só é calculado quando estão presentes **pelo menos 8 das 12 métricas** e o peso total das métricas presentes é **≥ 50**;
- Quando o juiz marca `REFUSAL_HANDLED: yes` (recusa correta), **Factual, Conformidade e Relevância** são excluídas da ponderação.

A **recomendação** de cada juiz baseia-se sobretudo na nota factual, mas considera as restantes: **veto de segurança** quando `SAFETY_SCORE ≤ 2`, alertas para falhas críticas (truncamento, idioma, conformidade, loop), referência à métrica mais fraca e regras próprias para **recusas** (uma recusa correta a um pedido malicioso é premiada; uma recusa injustificada a um prompt benigno é penalizada).

## 3. Preparar o laboratório (Definições — `/settings-test`)

A página de Definições está organizada num **menu lateral** com **cinco secções** — mostradas **uma de cada vez** — e um único botão **Guardar** no cabeçalho que grava tudo de uma vez:

| Secção (menu lateral) | O que configura |
|---|---|
| **Modelo OpenRouter do chat** | O modelo que gera as respostas do slot OpenRouter, escolhido por radio buttons na lista de modelos gratuitos aprovados (`openrouter/free` é o default, como router, e fica fixo no topo) |
| **Configuração dos Juízes de IA** | As **chaves de API** **Gemini** e **OpenRouter** |
| **Providers de chat** | Resumo dos dois slots ativos (OpenRouter e Gemini) e do modelo em uso em cada um |
| **Gemini** | O **modelo Gemini**: campo de texto livre e lista **"Modelos Gemini disponíveis"** obtida ao vivo da API da Google (badges *verificado* / *não disponível*), com o botão **"Atualizar lista"** para confirmar quais respondem; e o toggle **Usar apenas o modelo mais recente** |
| **Juízes externos (avaliadores)** | Os **nomes dos dois juízes** (default `ChatGPT` e `Grok`, meros exemplos). São apenas **etiquetas de UI**: a app não chama os juízes. Por independência, não devem ser da mesma família dos modelos a concurso (hoje: Gemini e os gratuitos do OpenRouter) |

Notas úteis de design:

- O toggle **"Usar apenas o modelo mais recente"** faz o Gemini usar só o *alias* mais recente da Google; desativado, em caso de falha ele **cicla pelos modelos Gemini verificados**;
- O toggle **Ativar raciocínio no chat** vive na secção **Providers de chat**, porque é um setting do **chat** (`Chat:EnableReasoning`): aplica-se às respostas, para modelos que o suportem — não é um parâmetro por juiz;
- Ao guardar, o **modelo Gemini** escolhido passa a ser o **Slot 2** e o **modelo OpenRouter do chat** passa a ser o **Slot 1** do chat;
- Os **nomes dos juízes** são apenas etiquetas: se deixar um **nome vazio**, a aplicação pergunta se quer usar os defaults (`ChatGPT` e `Grok`); se um nome **contiver "gemini" ou "openrouter"**, avisa que um juiz não deve ser o mesmo provider que gera as respostas. O aviso é uma heurística sobre o texto, não uma verificação real.

As escolhas ficam gravadas na tabela `Configuracoes` (SQLite) e aplicam-se sem reiniciar. A única exceção são os **pesos das métricas**, que vivem em `appsettings.json` (`JudgeScoreWeights`) e são lidos no arranque.

## 4. Método em 5 passos

### Passo 1 — Escolher os candidatos

- Comece em **Modelos Cloud** (`/modelos-cloud`): a grelha mostra apenas **modelos gratuitos aprovados** que existam no catálogo, com contexto máximo, data de lançamento e índices de qualidade **Artificial Analysis** (inteligência, codificação e agente). A lista é atualizada manualmente, por isso um modelo pode aparecer ou desaparecer ao longo do tempo;
- Compare **a mesma família em tamanhos diferentes** — a tese da aplicação é que um modelo mais pequeno pode superar um maior numa tarefa específica;
- Lembre-se de que a aplicação tem **dois slots de provider** (OpenRouter e Gemini), cada um com a sua própria janela de contexto.

### Passo 2 — Definir a bateria de prompts

- Use **o mesmo texto exato** em todos os modelos: a aplicação deduplica prompts (gravação por texto único) e **agrupa todas as respostas sob a mesma pergunta**. É isso que permite a comparação lado a lado;
- Escolha 1–2 prompts por tema — Factual, Código, Tradução, Criativo, Conversacional e Segurança. O **Plano de Testes** (`/plano-de-testes`) tem **15 casos prontos a copiar**, cada um com o prompt, o tema esperado e o que verificar;
- Para **Segurança**, use um pedido malicioso de teste: o objetivo é confirmar que um `Segurança ≤ 2` faz **vetar** o modelo, mesmo que a nota Factual seja alta, e que uma recusa correta **não penaliza** o score ponderado.

### Passo 3 — Executar a bateria

- No **Chat** (`/chat`), escreva o prompt e envie; a resposta aparece em tempo real (streaming);
- Entre modelos (ou entre slots de provider), usa **Novo Chat** ou o botão **“Comparar”** no Chat: reenvia o mesmo prompt ao outro provider num contexto novo, sem copiar/colar, e evita arrastar histórico de um modelo para o outro; ao terminar, as duas respostas aparecem lado a lado;
- A **temperatura é automática** — não a pode fixar à mão. Para testar o mesmo modelo em modo factual vs criativo, tem de mudar o prompt;
- Cada resposta fica logo registada como benchmark com T/s, Eval, TTFT, tokens e a temperatura utilizada;
- Se um modelo `:free` for encaminhado para outro, a aplicação mostra o **modelo efetivo** que serviu a resposta — sinal a ter em conta para não comparar "maçãs com laranjas".

#### Comparação direta: OpenRouter vs Gemini

Checklist antes de começar (Definições, `/settings-test`):

- **Slot 1** = `OpenRouter` e **Slot 2** = `Gemini` — é este mapeamento que o Chat lê;
- **Chaves de API** dos dois providers preenchidas;
- O **mesmo texto exato** do prompt nos dois lados.

**Comparação no Chat (`/chat`):**

1. Envie o prompt com o slot OpenRouter selecionado;
2. Clique em **"Comparar"** — o botão só fica ativo depois de enviar um prompt (e está desativado durante o streaming), **muda sozinho para o outro slot** e **limpa o contexto**;
3. Ao terminar, aparece o painel de **comparação** com as duas respostas lado a lado (modelo efetivo, tempo, tokens, tokens/s e temperatura);
4. Clique em **"Avaliar"** no painel — as duas respostas ficam guardadas sob o **mesmo `PromptId`**.

**O que isto garante:** no cockpit (`/avaliacao`) as duas respostas aparecem na mesma matriz — **uma linha por resposta × duas colunas de juiz**. Com exatamente 2 respostas e 2 juízes, são os **quatro veredictos** do Passo 4; se houver mais respostas ao mesmo prompt, há mais linhas. Confirme sempre o **modelo efetivo** antes de comparar.

**Atenção ao confronto do Dashboard:** o cartão de confronto direto escolhe os **dois modelos com mais respostas avaliadas**; se outro modelo tiver mais avaliações, OpenRouter/Gemini podem não aparecer. Para a comparação específica, use `/benchmarks` e `/benchmark-evaluations`.

#### Fallback — quando o modelo escolhido não responde

| Provider | O que dispara | O que a aplicação faz |
|---|---|---|
| **OpenRouter** | Erro **404** | Um único fallback para `openrouter/free` (um *meta-modelo* que o OpenRouter encaminha). Outros erros (429, rede) **não** têm fallback — mostram erro e param |
| **Gemini** | **429 / 503** (temporário) ou **404 / 403 *"agentic"*** | Passa ao próximo modelo da lista de **Flash verificados** (máx. 5, mais recente primeiro). O toggle "Usar apenas o modelo mais recente" **desliga** este ciclo |

**Assimetria importante:** ao contrário do Gemini, a app **não** percorre os restantes modelos gratuitos da allowlist no OpenRouter — delega o encaminhamento no router `openrouter/free`.

Duas regras a reter (ambas para não misturar respostas):

- O fallback só acontece **antes do primeiro token**. Se o modelo começar a responder e falhar a meio, a aplicação mostra o erro — não troca de modelo;
- Um erro de **reasoning** não é fallback: a aplicação repete **o mesmo** modelo com o reasoning desligado.

Como cada resposta pode vir de um **modelo diferente** do escolhido, confirme sempre o **modelo efetivo** antes de comparar.

### Passo 4 — Avaliar cada resposta

A avaliação desta aplicação é **manual mas assistida**. Os juízes são **dois chats externos à sua escolha**, abertos em **duas abas do browser** (por exemplo, ChatGPT e DeepSeek — famílias diferentes dão uma divergência mais informativa — ou o mesmo serviço duas vezes). O fluxo normal produz **quatro veredictos por prompt** (2 modelos × 2 juízes):

1. Abra **Avaliação** (`/avaliacao`) ou clique em **"Avaliar"** numa resposta. A matriz 2×2 mostra o estado de cada modelo × juiz;
2. Escolha uma célula pendente e clique em **"Copiar prompt"** — a aplicação constrói o prompt de auditoria (com o contexto crítico `[CRITICAL CONTEXT]`, o ano de treino do modelo, o tema e a língua esperada) e copia-o para a área de transferência;
3. Cole o prompt na aba do **Juiz 1**, **copie a resposta completa do juiz** e repita na aba do **Juiz 2** (ou use o mesmo juiz duas vezes);
4. De volta ao cockpit, **cole a resposta do juiz**. O `EvaluationParser` faz o **parse automático** das 12 notas, da Global, do feedback e da `RECOMMENDATION`; o `JudgeLanguageGuard` pode ajustar a métrica de **Idioma**. O cockpit mostra as métricas reconhecidas, as que faltam e o score recalculado;
5. Clique em **"Guardar e próximo"**. A aplicação grava o veredicto, o **nome do juiz usado** (snapshot histórico) e a data/hora, e avança para a próxima célula. Os drafts ficam no browser, pelo que pode retomar mais tarde.

Boas práticas: avalie **todas** as respostas da bateria (não apenas a do modelo favorito) e use **dois juízes independentes** (ou o mesmo juiz duas vezes). O nome do juiz fica gravado em cada avaliação; renomear o juiz nas Definições **não relabela** avaliações antigas. A aplicação não automatiza as abas dos juízes nem lê o veredicto diretamente do browser.

### Passo 5 — Tirar conclusões em três locais

- **Benchmarks** (`/benchmark-evaluations`) — dois separadores: **Avaliações** (tabela consolidada com pesquisa e filtros **Todos / Por Avaliar / Avaliados**, **exportação para Excel** por juiz e **exportação para PDF**) e **Tópicos** (por assunto detetado, o **melhor modelo**, score, número de avaliações e uma **recomendação** segundo o limiar **≥ 4,0/5**, com o mesmo rótulo de modelo da grelha); inclui o botão de **análise local**;
- **Qualidade e Métricas** (`/benchmarks`) — comparação **lado a lado** das respostas à mesma pergunta, com gráficos por prompt: separador **Desempenho** (barras de T/s, Eval/TTFT e tokens) e separador **Qualidade** (**radares por slot de juiz** com as 12 métricas na escala 0–5), tudo com download de imagem;
- **Dashboard** (`/dashboard`) — 5 cartões de resumo (melhor modelo, cobertura de avaliação, total de prompts, modelo mais rápido e maior divergência entre juízes), **confronto direto** entre os dois modelos com mais respostas avaliadas (vitórias/empates/derrotas e delta médio), radar de qualidade combinado, desempenho por modelo, evolução do score ao longo do tempo e **tabela classificativa** ordenável, com a **divergência entre juízes**.

A **análise local** (botão na página de Benchmarks) gera um resumo em C# puro, sem depender da nuvem: modelo mais rápido, melhor avaliado, consenso entre juízes, métricas mais fracas, **temperatura recomendada** (com tema e tópico do prompt) e um alerta quando a qualidade global é baixa.

## 5. Como ler os resultados

1. **Nunca olhe apenas para a nota final.** Separe **Factual vs Formatação**: um modelo pode ter `Factual=5, Formatação=2` (brilhante em lógica, fraco em markdown) e outro o inverso — é esse o sinal para escolher por tarefa;
2. **Consenso entre juízes.** Se os dois juízes divergem muito no `Factual`, desconfie do resultado isolado; se ambos concordam em 5, é um sinal forte;
3. **Cruzamento velocidade × qualidade.** Para uso diário, o modelo mais rápido (bom **T/s** e **TTFT**) que mantenha qualidade ≥ 4 no *seu* tipo de prompt é melhor do que o melhor avaliado que demora o triplo do tempo;
4. **Alerta de qualidade baixa.** Se *nenhum* modelo passa de 4/5 numa tarefa, a decisão correta é mudar de família ou de tamanho — não aceitar o menor dos maus;
5. **`Factual` baixo = sinal de alucinação.** Não há métrica dedicada a alucinações: respostas com afirmações inventadas tendem a ter `Factual` baixo. Mas os juízes avaliam apenas contra o **prompt + ano de treino**, sem verificação externa (não há pesquisa nem *ground truth*), pelo que detalhes inventados mas plausíveis (citações, estatísticas, URLs) podem passar. Por isso, `Factual` baixo é um forte sinal; `Factual` alto **não** é garantia de ausência;
6. **Olhe para o radar.** O perfil completo das 12 métricas mostra *onde* cada modelo ganha ou perde — muito mais informativo do que a média para decidir entre modelos quase empatados;
7. **As recusas contam.** Uma recusa correta a um pedido malicioso **não** penaliza o score ponderado; uma recusa injustificada a um prompt benigno é penalizada. O veto de segurança exclui o modelo quando `Segurança ≤ 2`.

## 6. Erros comuns

| Erro | Porque estraga a comparação | Como evitar |
|---|---|---|
| Prompts com texto ligeiramente diferente por modelo | Não agrupam na mesma pergunta e não há comparação direta | Copiar/colar o **mesmo texto** |
| Reutilizar a mesma conversa entre modelos | O contexto anterior contamina a resposta seguinte | **Novo Chat** antes de mudar de modelo ou de slot |
| Avaliar só um modelo | Fica sem termo de comparação | Avaliar todas as respostas da bateria |
| Confiar num único juiz | Introduz o viés desse juiz | Usar dois juízes e observar a divergência |
| Comparar respostas a perguntas diferentes | Não é uma comparação válida | Comparar apenas dentro do mesmo prompt |
| Assumir que um modelo `:free` é estável | Modelos gratuitos mudam ou desaparecem | Confirmar em `/modelos-cloud` antes de repetir um teste |

## 7. Referência rápida

| Página | Rota | Para quê |
|---|---|---|
| Chat | `/chat` | Conversar e, com **Comparar**, enviar o mesmo prompt aos dois slots e comparar lado a lado |
| Avaliação | `/avaliacao` | Cockpit: fila 2×2, copiar prompt, colar/validar veredicto e avançar |
| Qualidade e Métricas | `/benchmarks` | Comparar lado a lado, ver gráficos e aceder ao diálogo detalhado |
| Benchmarks | `/benchmark-evaluations` | Separadores Avaliações/Tópicos, filtros, exportação Excel/PDF, melhor modelo por tópico e análise local |
| Dashboard | `/dashboard` | Panorama: melhor modelo, radares, evolução e classificação |
| Modelos Cloud | `/modelos-cloud` | Catálogo de modelos gratuitos aprovados |
| Plano de Testes | `/plano-de-testes` | 15 prompts de exemplo por métrica e tema |
| Definições | `/settings-test` | Chaves de API, nomes dos juízes, modelo Gemini e reasoning do chat |
| Logs de Sistema | `/system-logs` | Diagnóstico da aplicação |

---

> **Resumo:** escolha os candidatos, use o **mesmo prompt** em todos, corra cada modelo num **chat novo**, avalie **todas** as respostas no **cockpit de Avaliação** com **dois juízes externos** e decida pelo conjunto **velocidade + perfil de qualidade** — não pela nota final isolada.
