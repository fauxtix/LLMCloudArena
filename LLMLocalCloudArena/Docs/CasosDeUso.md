# Casos de Uso, Personas e User Stories — LLM Cloud Arena

Este documento descreve **quem** usa a aplicação, **o que** quer alcançar e **como** a app o ajuda a consegui-lo. Complementa o [`Guia_Utilizador.md`](./Guia_Utilizador.md), o [`FAQ.md`](./FAQ.md) e o [`README.md`](../../README.md).

> Versão inglesa: [`CasosDeUso.en.md`](./CasosDeUso.en.md).

---

## 1. Personas

| Persona | Descrição | Objetivo principal | Funcionalidades mais relevantes |
|---|---|---|---|
| **Ana — utilizadora diária** | Quer conversar com modelos gratuitos sem pagar subscrições; não quer configurações complexas. | Ter um chat bom e gratuito e, quando duvida, saber qual dos modelos gratuitos responde melhor. | Chat, Comparar, Histórico, Definições |
| **Bruno — decisor técnico** | Escolhe o modelo para tarefas concretas da equipa (código, textos, perguntas factuais) e precisa de dados, não de opiniões. | Comparar modelos com um método reprodutível e escolher vencedor por prompt/tópico. | Avaliação (cockpit), Benchmarks, Tópicos, Dashboard, exportações |
| **Carla — developer curioso** | Faz clone do repositório para aprender integração multi-provider em .NET/Blazor. | Perceber SSE, fallbacks, gestão de contexto e arquitetura. | Docs (`Funcionalidades`, `Arquitetura`), código, README |
| **Diogo — utilizador que retoma** | Já avaliou alguns prompts há semanas e quer continuar/consultar sem perder dados. | Retomar conversas e avaliações guardadas localmente. | Histórico, drafts do cockpit, SQLite local, exportar/importar JSON |

---

## 2. User Stories (com critérios de aceitação)

### US-01 — Conversar com modelos gratuitos
*Como utilizador, quero enviar um prompt e receber a resposta em streaming, para usar a app como chat diário.*

- **Critérios de aceitação:**
  - A resposta aparece progressivamente no ecrã;
  - É mostrado o modelo, o tempo de resposta e a temperatura usada;
  - A resposta é guardada automaticamente como benchmark;
  - É possível cancelar a geração a qualquer momento.

### US-02 — Comparar dois modelos com o mesmo prompt
*Como decisor, quero enviar o mesmo prompt aos dois slots e ver as respostas lado a lado, sem copiar/colar.*

- **Critérios de aceitação:**
  - Estão disponíveis **Repetir no outro slot** e **Comparar** a partir do Chat;
  - As duas respostas ficam associadas ao mesmo prompt (deduplicado);
  - A vista de comparação mostra modelo, tempo, tokens, tokens/s e temperatura;
  - É possível abrir a avaliação diretamente a partir da comparação.

### US-03 — Avaliar respostas com dois juízes externos
*Como decisor, quero colar o veredicto de dois chats externos e obter as 12 notas parseadas, para evitar transcrição manual.*

- **Critérios de aceitação:**
  - O cockpit mostra a matriz 2×2 (modelos × juízes);
  - O prompt de auditoria inclui `[CRITICAL CONTEXT]`, tema, tópico e língua esperada;
  - O parser reconhece as 12 métricas, a nota Global, o feedback e a `RECOMMENDATION`;
  - A app avisa se faltarem métricas e recalcula o score antes de guardar;
  - O nome do juiz usado fica guardado como snapshot histórico.

### US-04 — Perceber porque é que um modelo perdeu
*Como decisor, quero ver métricas isoladas (Factual, Formatação, Segurança, etc.), para distinguir substância de aparência.*

- **Critérios de aceitação:**
  - Existe separação entre score factual, formatação e score final;
  - É apresentada a recomendação de cada juiz e a métrica mais fraca;
  - `Halo Effect` tem peso 0 e é apenas métrica de controlo;
  - Uma recusa correta não é penalizada no score ponderado.

### US-05 — Analisar resultados localmente
*Como utilizador, quero um resumo inteligente dos meus dados sem enviar nada para a nuvem.*

- **Critérios de aceitação:**
  - `LocalAnalysisService` gera conclusões (modelo mais rápido, melhor avaliado, divergência entre juízes, etc.);
  - A análise corre em C# puro, sem chamadas externas;
  - É executável a partir de Benchmarks/Qualidade e Métricas.

### US-06 — Ver o melhor modelo por tópico
*Como decisor, quero saber qual é o melhor modelo para História, Ciência, Tecnologia, etc.*

- **Critérios de aceitação:**
  - O separador **Tópicos** agrupa por assunto detetado;
  - Mostra melhor modelo, score, número de avaliações e badge de recomendação (≥ 4,0/5);
  - Usa o mesmo rótulo de modelo da grelha de avaliações.

### US-07 — Exportar resultados para partilhar
*Como decisor, quero exportar para Excel e PDF para partilhar com a equipa.*

- **Critérios de aceitação:**
  - Excel com uma worksheet por juiz (Slot 1/Slot 2);
  - PDF com relatório detalhado por modelo;
  - Os ficheiros são descarregados para a pasta de Downloads do browser.

### US-08 — Saber que modelo gratuito está disponível
*Como utilizador, quero ver apenas modelos gratuitos que realmente funcionam.*

- **Critérios de aceitação:**
  - A grelha mostra só modelos presentes no catálogo atual, com pricing zero e na allowlist aprovada;
  - Modelos `:free` descontinuados deixam de aparecer automaticamente;
  - São mostrados contexto, data de lançamento e índices Artificial Analysis quando disponíveis.

### US-09 — Ajustar o comportamento da IA
*Como utilizador avançado, quero editar os prompts de sistema e templates sem sair da app.*

- **Critérios de aceitação:**
  - Editor de ficheiros `.txt`/`.md` de `Prompts/`;
  - Alterações aplicam-se na utilização seguinte;
  - É possível gravar ou cancelar sem alterações acidentais.

### US-10 — Recuperar de falhas de provider
*Como utilizador, quero que a app trate automaticamente de erros transitórios.*

- **Critérios de aceitação:**
  - OpenRouter 404 → fallback único para `openrouter/free`;
  - Gemini 404/429/503 → ciclo por modelos alternativos;
  - 403 "agentic" → toast + próximo modelo da lista;
  - 400 com "reasoning"/"thinking" → repetição automática com reasoning desativado e aviso;
  - O modelo real que respondeu (`ModeloResolvido`) é visível.

### US-11 — Diagnosticar problemas
*Como utilizador, quero consultar os logs da aplicação sem aceder à base de dados.*

- **Critérios de aceitação:**
  - Página `/system-logs` com filtros por nível, pesquisa e detalhe de exceções;
  - Eliminação seletiva de logs.

### US-12 — Retomar trabalho anterior
*Como utilizador que retoma, quero reabrir conversas e não perder rascunhos de avaliação.*

- **Critérios de aceitação:**
  - Histórico de conversas com exportar/importar JSON;
  - Drafts do cockpit guardados no browser;
  - Dados locais em `cloud_arena.db`.

---

## 3. Use Cases

### UC-01 — Fazer uma comparação A/B (fluxo principal)

| Campo | Descrição |
|---|---|
| **Ator** | Utilizador |
| **Pré-condições** | Chaves OpenRouter e Gemini configuradas em `/settings-test` |
| **Gatilho** | O utilizador abre `/chat` e envia um prompt |

**Fluxo principal:**
1. O utilizador envia o prompt no Slot 1 (OpenRouter ou Gemini).
2. A app mede e mostra a resposta em streaming.
3. O utilizador clica em **Comparar**.
4. A app reenvia o mesmo prompt ao outro slot, num contexto novo.
5. A app apresenta as duas respostas lado a lado com métricas de desempenho.
6. As duas respostas ficam guardadas no mesmo prompt.

**Fluxos alternativos:**
- **A1 — Só uma chave configurada:** o chat funciona num slot; a comparação A/B fica indisponível.
- **A2 — Erro do provider:** aplicam-se os fallbacks automáticos (US-10).

**Pós-condições:** existe um prompt com duas respostas prontas a avaliar.

---

### UC-02 — Avaliar um prompt com dois juízes externos

| Campo | Descrição |
|---|---|
| **Ator** | Utilizador |
| **Pré-condições** | Prompt com respostas de dois modelos; dois chats externos abertos no browser |
| **Gatilho** | O utilizador abre `/avaliacao` ou clica em **Avaliar** numa resposta |

**Fluxo principal:**
1. A app mostra a matriz 2×2 e a fila de veredictos pendentes.
2. O utilizador copia o prompt de auditoria de uma célula.
3. Cola o prompt no juiz externo correspondente e submete.
4. Copia a resposta completa do juiz e cola-a no cockpit.
5. A app faz o parse das 12 notas, da Global, do feedback e da recomendação; aplica a guarda de língua.
6. O utilizador revê o score recalculado e clica em **Guardar e próximo**.
7. A app grava o veredicto com nome do juiz, origem e data/hora, e avança para a próxima célula pendente.

**Fluxos alternativos:**
- **A1 — Veredicto incompleto:** a app avisa quais as métricas em falta; o utilizador cola novamente ou guarda como feedback simples.
- **A2 — Texto sem marcadores:** pode ser guardado como feedback simples.
- **A3 — Fecha a app a meio:** os drafts ficam no browser e são retomados na próxima visita.

**Pós-condições:** veredicto persistido em `Respostas`; o painel atualiza score, recomendação e divergência entre juízes.

---

### UC-03 — Analisar resultados e escolher o modelo

| Campo | Descrição |
|---|---|
| **Ator** | Decisor |
| **Pré-condições** | Existirem avaliações guardadas |
| **Gatilho** | O utilizador abre `/benchmark-evaluations` ou `/dashboard` |

**Fluxo principal:**
1. Em **Benchmarks**, o utilizador consulta a grelha (pesquisa/filtros) ou o separador **Tópicos**.
2. Executa a **análise local** para obter conclusões e recomendações.
3. Consulta o **Dashboard**: melhor modelo, confronto direto, radar combinado, evolução do score e tabela classificativa.
4. Exporta Excel/PDF se precisar de partilhar.

**Fluxos alternativos:**
- **A1 — Dados insuficientes:** indicadores aparecem como n/d ou vazios; a app sugere completar avaliações em falta.

**Pós-condições:** o utilizador tem uma decisão baseada em dados e, opcionalmente, um relatório exportado.

---

### UC-04 — Configurar a aplicação pela primeira vez

| Campo | Descrição |
|---|---|
| **Ator** | Utilizador |
| **Pré-condições** | App a correr localmente; chaves gratuitas OpenRouter e Gemini |
| **Gatilho** | Primeira abertura em `/settings-test` |

**Fluxo principal:**
1. O utilizador cola as chaves Gemini e OpenRouter.
2. Escolhe o modelo de chat OpenRouter e o modelo Gemini.
3. Define os nomes dos juízes externos (apenas etiquetas).
4. Guarda; as escolhas ficam em `Configuracoes` (SQLite).

**Fluxos alternativos:**
- **A1 — Sem chaves:** o chat não funciona; não há avaliação automática de qualquer forma (juízes são externos).

---

### UC-05 — Gerir o histórico e os dados

| Campo | Descrição |
|---|---|
| **Ator** | Utilizador |
| **Pré-condições** | Existirem conversas/benchmarks |
| **Gatilho** | Painel **Histórico** ou ações de eliminação |

**Fluxo principal:**
1. O utilizador abre o Histórico e escolhe **Conversas** ou **Benchmarks**.
2. Reabre uma conversa ou exporta/importa conversas em JSON.
3. Em Benchmarks, pode eliminar registos individuais, filtrados, por avaliar/avaliados ou todo o histórico.

**Pós-condições:** dados locais atualizados em `cloud_arena.db`.

---

## 4. Fluxo global (resumo)

```mermaid
flowchart LR
    A[Obter chaves gratuitas] --> B[Configurar /settings-test]
    B --> C[Enviar prompt no Chat]
    C --> D[Comparar: 2 respostas no mesmo prompt]
    D --> E[Avaliar no cockpit: 2 juízes]
    E --> F[Benchmarks / Tópicos / Dashboard]
    F --> G{Decisão ou partilha}
    G -->|Exportar| H[Excel / PDF]
    G -->|Continuar| C
```

---

## 5. Requisitos não funcionais visíveis para o utilizador

| Requisito | Como se manifesta |
|---|---|
| **Custo zero** | Chat em free tiers; juízes em chats gratuitos; sem GPU |
| **Privacidade/localidade** | SQLite local; sem contas, telemetria ou multi-utilizador |
| **Reprodutibilidade** | Template, pesos e `[CRITICAL CONTEXT]` fixos |
| **Transparência** | Modelo resolvido, origem do juiz, snapshot do nome, limites documentados |
| **Resiliência** | Fallbacks, auto-retry de reasoning, drafts no browser, logs |
| **Acessibilidade/idioma** | PT/EN na interface e nos documentos; layout responsivo |
