# Contribuir para o LLM Cloud Arena

> **TL;DR (EN):** Personal open lab — small, focused PRs are welcome. Run locally on Windows + PowerShell 5.1 with .NET 10: `cd LLMLocalCloudArena; dotnet watch run` and open `https://localhost:7250`. After changing code, run `dotnet test LLMLocalCloudArena.Tests/LLMLocalCloudArena.Tests.csproj` and `dotnet build LLMLocalCloudArena.slnx`; any failing test blocks the task. Never commit `cloud_arena.db*` or `appsettings.Local.json` (they contain API keys). Follow existing patterns, keep diffs minimal, keep PT/EN docs in parity, and report vulnerabilities privately per `SECURITY.md`. `deploy-iis.yml` is manual and only applies to the maintainer's runner; `build.yml` is the relevant CI check.

Obrigado pelo interesse. Este é um **laboratório pessoal** mantido em aberto: sugestões, issues e PRs são bem-vindos, mas mantém as alterações pequenas e focadas.

## Antes de começar

- Lê o [`README.md`](README.md) e, se vens do repositório gémeo, o [`Paridade_OllamaArena.md`](LLMLocalCloudArena/Docs/Paridade_OllamaArena.md).
- As regras de trabalho para agentes/IA estão em [`AGENTS.md`](AGENTS.md) — incluem a obrigatoriedade de correr testes após alterar código.
- **Nunca** faças commit/push de `cloud_arena.db*` nem de `appsettings.Local.json` (têm chaves/API keys; estão no `.gitignore`).

## Ambiente

- Windows + PowerShell 5.1 (não usar `&&`; usar `;` ou condicionais).
- [.NET 10 SDK](https://dotnet.microsoft.com/download).
- Opcional: PowerPoint 2016+ para regenerar a apresentação (`Screenshots/gerar_apresentacao.ps1`).

## Correr localmente

```powershell
cd LLMLocalCloudArena
dotnet watch run
```

Abre `https://localhost:7250` (ou `http://localhost:5250`). Para configurar as chaves, usa `/settings-test` (ou user-secrets, ver README).

## Build e testes (obrigatório após alterar código)

```powershell
dotnet test LLMLocalCloudArena.Tests/LLMLocalCloudArena.Tests.csproj
dotnet build LLMLocalCloudArena.slnx
```

- A suite cobre helpers, serviços, propriedades calculadas dos modelos e integração SQLite em ficheiro temporário.
- Qualquer teste que falhe bloqueia a tarefa; atualiza as expectativas quando a mudança de comportamento é intencional.
- Mudanças apenas de UI/markup (`.razor` sem lógica) são cobertas pelo build.

## Convenções

- Seguir a estrutura, nomes e padrões do código existente (Blazor Server + FluentUI, Dapper, serviços em `Services/Implementations`, interfaces em `Services/Interfaces`).
- Diferenças mínimas: não refatorar nem corrigir código fora do âmbito do pedido.
- FluentUI Blazor v4.14: não inventar parâmetros (ex.: `FluentTextField` usa `TextFieldType`, largura via `Style="width: 100%"`); consultar o source/XML quando houver dúvida.
- Documentação: manter PT e EN em paridade (`README.md` ↔ `README.en.md`; ficheiros `*.md` com par `*.en.md`).

## Documentação e apresentação

- Docs técnicos em `LLMLocalCloudArena/Docs/`.
- Para regenerar a apresentação a partir das capturas (PNGs locais, não versionados):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File "LLMLocalCloudArena\Screenshots\gerar_apresentacao.ps1"
```

## CI/CD

- `build.yml`: restore + build Release + testes em push/PR para `main`/`master`.
- `deploy-iis.yml`: **manual** (`workflow_dispatch`) e só funciona num self-hosted runner registado na minha máquina. Não é necessário para contribuir.

## Segurança

- Não abras issues públicas com chaves de API, dados de conversas ou o ficheiro `cloud_arena.db`.
- Para vulnerabilidades, segue o [`SECURITY.md`](SECURITY.md).

## Pull requests

- Um tema por PR; descreve o problema e o que muda.
- Inclui testes quando alteras lógica.
- Confirma que o build e a suite passam antes de pedir revisão.
