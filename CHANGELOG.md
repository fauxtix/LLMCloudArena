# Changelog

Todas as mudanças relevantes neste repositório. Formato inspirado em [Keep a Changelog](https://keepachangelog.com/pt-PT/1.1.0/).

## [Não lançado]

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
