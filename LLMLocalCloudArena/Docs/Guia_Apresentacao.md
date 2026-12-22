# Guia: Apresentação de Screenshots (`LLM_Cloud_Arena_Apresentacao.pptx`)

> **TL;DR (EN):** How the screenshot deck is built and regenerated. `LLMLocalCloudArena/Screenshots/` holds the raw PNG captures (local, gitignored) and the generated `LLM_Cloud_Arena_Apresentacao.pptx` (versioned, 16:9). To rebuild it after updating screenshots on Windows with PowerPoint 2016+, run: `powershell -NoProfile -ExecutionPolicy Bypass -File "LLMLocalCloudArena\Screenshots\gerar_apresentacao.ps1"`. The script reads the PNGs plus the two intro images in `wwwroot/images/`, applies a dark-blue Fluent template with transitions and 10 s auto-advance, and saves/overwrites the `.pptx`. Adapted from the twin `fauxtix/OllamaArena` repo.

O repositório inclui a pasta **`LLMLocalCloudArena/Screenshots/`** com capturas de ecrã (PNG) das principais páginas e diagramas da aplicação, e a apresentação **`LLM_Cloud_Arena_Apresentacao.pptx`** (16:9), que as organiza num deck.

## 1. Conteúdo da pasta `Screenshots/`

| Item | Descrição |
|---|---|
| `*.png` | Capturas de ecrã e diagramas (Chat, Avaliação, Benchmarking, Dashboard, Catálogo de Modelos, Prompts, Testes, Logs, fluxos CI/CD, BD, etc.). Cada imagem ocupa uma slide com legenda limpa: o prefixo numérico `N_` (se existir) é removido, `_` passa a espaço e o camelCase é separado por palavras. |
| `LLM_Cloud_Arena_Apresentacao.pptx` | **Apresentação gerada** a partir das capturas (ver estrutura abaixo). É o artefacto versionado no Git. |
| `gerar_apresentacao.ps1` | Script PowerShell (COM do PowerPoint) que regenera o `.pptx` a partir das capturas presentes na pasta. |

> Os PNGs são as imagens em bruto usadas na apresentação; estão listados no `.gitignore` (não versionados) para evitar duplicar ~25 MB que já viajam dentro do `.pptx`. Se passarem a ser referenciados no README, remova a linha correspondente do `.gitignore`.

## 2. Estrutura do deck (16:9 — 960 × 540 pt)

1. **Slide de título** — "LLM Cloud Arena - Screenshots" + subtítulo com o nº de capturas.
2. **2 slides de introdução** com imagens de marca de `wwwroot/images/`:
   - `LLMLocalCloudArena.jpg` → "LLM Cloud Arena";
   - `LLMLocalCloudArena_en.jpg` → "LLM Cloud Arena (EN)".
3. **1 slide por screenshot** — imagem centrada (proporção mantida) + legenda no rodapé.

## 3. Template, transições e avanço

- **Template profissional IT (desenhado por código):** fundo com gradiente azul-escuro (`#0B1E3D → #142F5C`), barra de acento Fluent `#0078D4` no topo e rodapé com "LLM Cloud Arena" + número do slide.
- **Transições modernas (Office 2016+):** Fade na abertura; nos screenshots, um ciclo de efeitos modernos (~1 s cada), com fallback automático para Fade se um efeito não for suportado.
- **Avanço:** clique/tecla **ou** automático após **10 s**.

## 4. Como regenerar

**Pré-requisitos:** Windows com **PowerPoint 2016+** instalado (o script usa automação COM `PowerPoint.Application`).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File "LLMLocalCloudArena\Screenshots\gerar_apresentacao.ps1"
```

O script:

1. Lê os `*.png` da própria pasta (ordenados por ordem natural) e as duas imagens de introdução em `wwwroot/images/`;
2. Constrói o deck (título → intros → screenshots) aplicando o template, as transições e o avanço de 10 s;
3. Grava/sobrescreve `LLM_Cloud_Arena_Apresentacao.pptx` na mesma pasta;
4. Reabre o ficheiro em modo só-leitura e imprime a verificação (`slides=… tamanho=… bytes`), fechando o PowerPoint no fim.

Para atualizar a apresentação, substitua/adiciona capturas na pasta e volte a correr o script.

## 5. Relação com o repositório gémeo

Este guia e o script são adaptados do repositório **`fauxtix/OllamaArena`** (`OllamaArena/Screenshots/gerar_apresentacao.ps1` e `Docs/Guia_Apresentacao.md`), que aplica o mesmo processo às capturas da versão local. Aqui muda apenas o nome do ficheiro de saída, o rodapé do template e as imagens de introdução.
