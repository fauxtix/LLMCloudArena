using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services;

namespace LLMLocalCloudArena.Components.Pages;

public partial class TestPlan
{
    private const string PlanFolder = "PlanoDeTestes";
    private const string PlanFileBase = "Prompts_Teste_Juiz";

    [Inject] protected ILogger<TestPlan> Logger { get; set; } = default!;
    [Inject] protected IDialogService DialogService { get; set; } = default!;
    [Inject] protected PromptFilesService PromptFilesService { get; set; } = default!;
    [Inject] protected MarkdownRenderer MarkdownRenderer { get; set; } = default!;
    [Inject] protected IJSRuntime JS { get; set; } = default!;

    public string RenderedHtml { get; set; } = string.Empty;

    protected string? _planFile;
    private bool _isLoading = true;
    private ElementReference _markdownContainer;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _isLoading = true;

            var ficheiros = PromptFilesService.GetPromptFiles(PlanFolder) ?? [];
            _planFile = ResolvePlanFileName(ficheiros);

            if (!string.IsNullOrEmpty(_planFile))
            {
                await LoadPlanFileContent(_planFile);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao inicializar o plano de testes.");
            await DialogService.ShowErrorAsync(L["TestPlan.InitError"]);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private static string? ResolvePlanFileName(IReadOnlyCollection<string> ficheiros)
    {
        var codigo = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();

        IEnumerable<string> candidatos = codigo == "pt"
            ? [$"{PlanFileBase}.md"]
            : [$"{PlanFileBase}.{codigo}.md", $"{PlanFileBase}.md"];

        return candidatos.FirstOrDefault(c => ficheiros.Contains(c, StringComparer.OrdinalIgnoreCase));
    }

    private async Task LoadPlanFileContent(string filename)
    {
        try
        {
            _isLoading = true;
            StateHasChanged();

            var content = await PromptFilesService.GetPromptFileContentAsync(filename, PlanFolder);
            RenderedHtml = content is null ? string.Empty : MarkdownRenderer.Render(content);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao obter o ficheiro do plano de testes: {File}", filename);
            await DialogService.ShowErrorAsync(L["TestPlan.LoadError"]);
        }
        finally
        {
            _isLoading = false;
            StateHasChanged();
        }
    }

    private async Task ScrollToTopAsync()
    {
        await JS.InvokeVoidAsync("scrollElementToTop", _markdownContainer);
    }
}
