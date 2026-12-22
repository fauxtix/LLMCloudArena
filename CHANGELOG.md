# Changelog

> **TL;DR (EN):** Repository change history in [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) style. Entries are written in Portuguese; see the `[Não lançado]` (Unreleased) and `[0.1.0]` sections for fixes, performance, maintenance, UI and documentation changes.

Todas as mudanças relevantes neste repositório. Formato inspirado em [Keep a Changelog](https://keepachangelog.com/pt-PT/1.1.0/).

## [Não lançado]

### Corrigido
- Chat: respostas OpenRouter/Gemini voltam a fazer streaming incremental (o corpo SSE deixou de ser lido por inteiro antes de mostrar os tokens) e a resposta HTTP é libertada em caso de erro de leitura.
- Ranking, análise local e separador Tópicos usam a mesma regra de recusa correta (`REFUSAL_HANDLED`): Factual/Compliance/Relevance são excluídas da ponderação também na análise e nos tópicos.
- UPSERT de prompts: repetir o mesmo texto mantém intactos `Descricao` e `Temperatura` do prompt existente.
- Importação de conversas: em erro a transação faz rollback e devolve `(0, 0)` em vez de contagens parciais.
- Corte de histórico para a janela de contexto nunca devolve o histórico original não truncado quando a última mensagem não é `user`.
- Chat: `finally` do envio usa o `CancellationTokenSource` e a mensagem locais, evitando persistir a mensagem do utilizador como resposta ou libertar o CTS de outro envio.
- Benchmarks: o aviso da análise local conta corretamente respostas por avaliar quando as notas ainda são nulas.

### Desempenho
- Chat: chunks sem alteração visual (p. ex. raciocínio oculto com `EnableReasoning` desligado) deixam de disparar re-render/scroll; o scroll durante o streaming é limitado a ~20 atualizações/s e deixou de existir o atraso fixo de 10 ms por chunk.
- Logs por linha/chunk de raciocínio do OpenRouter/Gemini passam de `Information` para `Debug`, reduzindo escritas no SQLite durante o streaming.

### Manutenção
- Allowlist OpenRouter: removidas 4 entradas que já não existem no catálogo público (`nvidia/nemotron-3-super-120b-a12b:free`, `minimax/minimax-m3:free`, `minimax/minimax-m2.7:free`, `z-ai/glm-5.2:free`) e acrescentado `z-ai/glm-5.3:free` (sucessor do GLM 5.2, `text->text`; teste mínimo devolveu 429 transitório de provider sobrecarregado); restantes modelos aprovados atualizados nos testes.
- Projeto de testes: `Microsoft.Extensions.Validation` fixado em `10.0.16` (corrige o aviso `NU1903` / GHSA-rqwp-67g9-2w53 transitivo); sem alteração ao runtime publicado.

### Interface
- Nova página `/ajuda` com separadores **Guia do Utilizador** e **FAQ** (Markdown localizado PT/EN) e botão **Ajuda** no cabeçalho.
- Links relativos na página `/ajuda`: **FAQ** ↔ **Guia do Utilizador** alternam o separador na própria app (`?tab=faq` / `?tab=guide`) sem recarregar; restantes documentos abrem no GitHub em novo separador.
- Tooltips contextuais para **Cobertura**, **Divergência entre juízes** (Dashboard) e **TTFT** (comparação no Chat).
- Documentos `Docs/Guia_Utilizador*.md` e `Docs/FAQ*.md` incluídos no output da aplicação.

### Documentação
- `Docs/CasosDeUso.md` + `.en.md`: personas, 12 user stories com critérios de aceitação, 5 use cases e diagrama Mermaid.
- `Docs/Guia_Utilizador.md` + `.en.md`: tutorial do zero à primeira comparação, apoio, boas práticas e problemas comuns.
- `Docs/FAQ.md` + `.en.md`: perguntas frequentes (custo, juízes, privacidade, uso, deploy).
- `Docs/Glossario.md` + `.en.md`: glossário PT/EN de termos da app e do método.
- `Docs/Paridade_OllamaArena.md`: mapeamento comum/exclusivo/deliberadamente diferente com o repo gémeo.
- `CONTRIBUTING.md` e `CHANGELOG.md`.
- READMEs PT/EN: tabela de documentação técnica e ligação aos novos documentos e ao repositório gémeo.

## [0.1.0] — 2026-12-21

### Adicionado
- `Docs/Funcionalidades.md`, `Docs/Arquitetura.md`, `Docs/schema.sql`, `Docs/Guia_Apresentacao.md`.
- `Screenshots/gerar_apresentacao.ps1`: gera `LLM_Cloud_Arena_Apresentacao.pptx` a partir das capturas (adaptado do OllamaArena).
- READMEs PT/EN: secções **Screenshots e apresentação**, **Guia Prático de Engenharia Cloud**, **Ecossistema: os dois repositórios gémeos**, **Segurança e privacidade**, nota sobre o deploy IIS manual e tabela de documentação técnica.
- `.gitignore`: PNGs em `Screenshots/` ignorados (já embebidos no `.pptx` versionado).
