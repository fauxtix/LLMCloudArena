# Guia do Utilizador — LLM Cloud Arena

Do zero à primeira comparação em ~10 minutos. Para o enquadramento e limites da app, ver [`README.md`](../../README.md), [`CasosDeUso.md`](./CasosDeUso.md) e [`FAQ.md`](./FAQ.md).

## 1. Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download);
- Uma chave **OpenRouter** (gratuita) e uma chave **Google Gemini** (free tier) — são necessárias as duas para o fluxo 2×2;
- Um browser com dois chats externos abertos para servirem de juízes (ChatGPT, Copilot, DeepSeek, Claude, Qwen…). Não precisam de chave nem subscrição paga.

## 2. Arrancar a aplicação

```powershell
cd LLMLocalCloudArena
dotnet watch run
```

Abrir `https://localhost:7250` (ou `http://localhost:5250`). No primeiro arranque é criada automaticamente a base de dados `cloud_arena.db`.

## 3. Configurar (`/settings-test`)

1. Abrir **Definições** no menu lateral.
2. Em **Configuração dos Juízes de IA**, colar as chaves OpenRouter e Gemini e guardar.
3. Em **Modelo OpenRouter do chat**, escolher um modelo gratuito da allowlist (ou `openrouter/free`).
4. Em **Gemini**, escolher o modelo (`gemini-flash-latest` por omissão) ou ativar **Usar apenas 'gemini-flash-latest'**.
5. Em **Juízes externos (avaliadores)**, manter ou renomear as etiquetas (por omissão `ChatGPT` e `Grok`).
   > **Regra de independência:** não escolher como juiz uma família igual à dos modelos a concurso (ex.: não usar Gemini/OpenRouter como juiz; cuidado com Copilot = GPT).
6. Clicar em **Guardar**.

## 4. Primeira conversa e comparação A/B

1. Abrir **Chat** (`/chat`) e escrever um prompt. A resposta aparece em streaming com tempo, tokens/s e temperatura.
2. Clicar em **Comparar** (ou **Repetir no outro slot**): o mesmo prompt é enviado ao outro provider num contexto novo.
3. Ver as duas respostas lado a lado (modelo, tempo, tokens, tokens/s, temperatura).
4. As duas respostas ficam guardadas no mesmo prompt, prontas a avaliar.

## 5. Avaliar com dois juízes externos (`/avaliacao`)

1. Abrir **Avaliação**. A matriz 2×2 mostra o que falta avaliar (modelos × juízes).
2. Clicar em **Copiar prompt** numa célula. O prompt inclui contexto (`[CRITICAL CONTEXT]`), tema/tópico e língua esperada.
3. Colar o prompt na aba do juiz correspondente e submeter.
4. Copiar a **resposta completa** do juiz e colá-la no cockpit.
5. Confirmar que as 12 métricas e a nota Global foram reconhecidas e rever o score recalculado.
6. Clicar em **Guardar e próximo** — a app avança para a próxima célula pendente.
7. Repetir para os restantes veredictos (4 por prompt: 2 modelos × 2 juízes).

> Se fechares a app, os rascunhos ficam no browser. Veredictos incompletos podem ser corrigidos antes de guardar.

## 6. Ler os resultados

- **Benchmarks** (`/benchmark-evaluations`): grelha com pesquisa/filtros, separador **Tópicos** (melhor modelo por assunto), **análise local**, exportação **Excel** e **PDF**, eliminação seletiva.
- **Qualidade e Métricas** (`/benchmarks`): vista por pergunta, gráficos de desempenho, radares por slot de juiz e edição manual detalhada.
- **Dashboard** (`/dashboard`): cartões de resumo, confronto direto, radar combinado, evolução do score e tabela classificativa.

Limiar de excelência usado nos badges: **≥ 4,0/5**.

## 7. Funcionalidades de apoio

| Funcionalidade | Onde | Para que serve |
|---|---|---|
| Catálogo de modelos | `/modelos-cloud` | Ver apenas modelos gratuitos aprovados e índices Artificial Analysis |
| Editar prompts | `/edit-prompts` | Ajustar `Prompts/*.txt` (system prompt, template de avaliação) |
| Plano de testes | `/plano-de-testes` | 15 casos de validação com tema esperado |
| Como comparar modelos | `/comparar-modelos` | Metodologia em 5 passos e erros comuns |
| Logs de sistema | `/system-logs` | Diagnosticar erros (Serilog em SQLite) |
| Histórico | Chat → Histórico | Reabrir conversas, exportar/importar JSON, consultar benchmarks |

## 8. Boas práticas

- Usar **Novo Chat** ao trocar de provider/slot para não misturar contextos.
- Manter o mesmo prompt para todos os modelos candidatos.
- Avaliar todos os prompts com os mesmos dois juízes antes de comparar números.
- Guardar capturas/exportações relevantes; os free tiers mudam sem aviso.
- Nunca usar como juiz um modelo da mesma família dos concorrentes.

## 9. Problemas comuns

| Sintoma | Causa provável | O que fazer |
|---|---|---|
| Chat não responde | Chave em falta/inválida | Confirmar em `/settings-test` e os logs |
| A/B indisponível | Só uma chave configurada | Configurar a segunda chave |
| Veredicto não reconhecido | Texto colado sem marcadores | Colar a resposta completa; ou guardar como feedback simples |
| Modelo `:free` desapareceu | Deixou de estar disponível no OpenRouter | Escolher outro da allowlist |
| Métrica aparece como n/d | Registo antigo sem valor cronometrado | Normal em dados antigos |
| Deploy IIS | Workflow manual e self-hosted runner do autor | Correr localmente com `dotnet watch run` |

Mais respostas no [`FAQ.md`](./FAQ.md).
