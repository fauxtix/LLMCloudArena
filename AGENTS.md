# AGENTS.md

## Regras de trabalho para agentes/IA neste repositório

### Testes — OBRIGATÓRIO após alterar código

Sempre que alterares código da app, corre a suite de testes antes de dar a tarefa como concluída:

```powershell
dotnet test LLMLocalCloudArena.Tests/LLMLocalCloudArena.Tests.csproj
```

E confirma que a app inteira compila sem erros (e sem warnings, quando possível):

```powershell
dotnet build LLMLocalCloudArena.slnx
```

A suite (`LLMLocalCloudArena.Tests`) contém:

- **Unit tests** de lógica pura (`Services/Helpers` + `Services`) — cobrem `ScoreCalculator`, `ResponseLanguageChecker`, `PromptThemeClassifier`, `JudgeLanguageGuard/JudgeOriginResolver`, `OpenRouterHelper`, `EvaluationParser`, `EvaluationCockpitService`, `TrainingYearResolver`, `TargetLanguageResolver`, `ChatMeasureTemperature`, `ChatComposerService`, `LocalAnalysisService`.
- **Testes de propriedades calculadas** dos modelos (`.TrainingYear`, `CoberturaPercentual`, formatadores do `BenchmarkResponse`).
- **Integration tests SQLite** (`Integration/`) em ficheiro temporário — cobrem `BenchmarkRepository`, `SettingsRepository`, `ConversationRepository` e a inicialização do schema (incluindo o índice único `IX_Prompts_TextoPrompt`).

Regras:

- Um teste que falhe **bloqueia** a tarefa — corrige o código (ou o teste, se a expectativa estiver errada).
- Para novas funcionalidades que alterem comportamento coberto por testes existentes, atualiza/aumenta as expectativas.
- Para mudanças de UI/markup (`.razor` sem lógica) o build já cobre; testes interactivos (chat/avaliação) requerem validação manual.

### Convenções

- ## Nomes de projeto/solução: `LLMLocalCloudArena.slnx` (não há `.sln`).
- ## A base SQLite runtime (`cloud_arena.db`) NÃO é versionada (`.gitignore`) — contém chaves de API.
- ## Não commitar sem o utilizador pedir explicitamente.

### Segurança — confirmação e sugestão antes de commit/push

- **Nunca** executar `git commit` ou `git push` sem instrução explícita do utilizador.
- Quando o trabalho estiver concluído e for necessário reportar o estado (por exemplo, indicar "nada foi comitado, a aguardar instruções"), **sugerir proativamente ao utilizador**:
  > "Antes de fazer o commit, pode invocar a skill `security-review` para verificar o diff (se estiver instalada e disponível)."
- Se o utilizador confirmar que quer verificar:
  1. Confirmar primeiro que `security-review` aparece na lista de skills disponíveis (ferramenta `skill`).
  2. Se existir, carregar e executar a revisão de segurança sobre o diff que seria comitado.
  3. Se não existir, informar o utilizador de que a skill não foi detetada e prosseguir apenas com a confirmação normal.
- Se forem encontrados problemas de nível **crítico** (`critical`) ou **alto** (`major`, na escala da skill `security-review`), **não concluir o commit/push**; reportar ao utilizador e aguardar decisão.
- Não invocar automaticamente esta skill em todas as alterações; a sugestão surge apenas no momento de confirmação antes do commit/push.

### Ponto de retoma — `Docs/backup.md` (resiliência a falhas a meio)

Como uma sessão/agente pode ficar **sem créditos a meio de uma implementação**, existe um ficheiro
de retoma: **`Docs/backup.md`**. Serve para o trabalho em curso não se perder quando o histórico da
conversa deixa de estar acessível.

Ciclo de vida (obrigatório):

1. **PRIMEIRO passo de qualquer `implement` — ANTES de editar o primeiro ficheiro de código:**
   criar/atualizar `Docs/backup.md` com: tarefa, âmbito, ficheiros que vão ser alterados + estado,
   progresso (o que já está feito / o que falta), verificação (resultado de `dotnet test` /
   `dotnet build` / validação manual pendente) e **como retomar**.
2. **Após o commit + push terminar**, **apagar** `Docs/backup.md`.
3. No `implement` seguinte, **recriar** de novo.

Regras:

- **NUNCA editar código antes de o `Docs/backup.md` da tarefa existir.** O backup é escrito
  primeiro; se os créditos acabarem a meio, tem de já haver um registo de onde retomar.
- O ficheiro é **local e NÃO versionado** (`Docs/backup.md` está no `.gitignore`) — nunca commitar.
- É um rascunho de retoma, **não** documentação do projeto — pode (e deve) ser apagado.
- Manter o **modelo** (secção "MODELO") no topo do ficheiro para reutilização.
- Só criar/atualizar/apagar quando houver trabalho de implementação em curso.

### Escopo — intervir APENAS no que é pedido (IMPORTANTE)

- **Regra dura**: alterar exclusivamente o que o utilizador pediu. **NÃO** "aproveitar" para melhorar, refatorar ou "corrigir" código relacionado que não foi mencionado e que já funciona.
- **Antes de qualquer alteração fora do âmbito estrito do pedido, parar e perguntar** ao utilizador. Nunca assumir intenção (ex. não inferir que "preciso de refatorar o filtro" quando só foi pedida a pesquisa de texto).
- **Não mexer em funcionalidades que funcionam e não foram referidas** (ex. botões de filtro, delete, export) — mesmo que a alteração pedida esteja relacionada.
- **Diffs mínimos**: antes de concluir, rever `git diff` e confirmar que só existe o que foi estritamente pedido. Se houver alterações estranhas ao pedido, revertê-las ou sinalizá-las ao utilizador.
- Sempre que houver várias formas de resolver (comportamento, API, estrutura), escolher a **menos invasiva** e semelhante a padrões já usados no projeto.

## Recordar

- O ambiente é Windows/PowerShell 5.1 — não usar `&&` para encadear comandos; usar `;` ou condicionais do PowerShell.
- Após editar código, esta regra de testar aplica-se sempre.
- **FluentUI Blazor (v4.14)**: não inventar parâmetros de componentes. Ex. `FluentTextField` NÃO tem `Type` (é `TextFieldType`) nem `Width` — para largura usar `Style="width: 100%"`. Em caso de dúvida, consultar o source em `github.com/microsoft/fluentui-blazor` (ex. `src/Core/Components/TextField/FluentTextField.razor.cs`) ou o ficheiro `.xml` em `~/.nuget/packages/microsoft.fluentui.aspnetcore.components/<version>/lib`.
