using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services;

namespace LLMLocalCloudArena.Components.Pages;

public partial class Ajuda
{
    private const string DocsFolder = "Docs";
    private const string GuideFileBase = "Guia_Utilizador";
    private const string FaqFileBase = "FAQ";

    [Inject] protected ILogger<Ajuda> Logger { get; set; } = default!;
    [Inject] protected IDialogService DialogService { get; set; } = default!;
    [Inject] protected PromptFilesService PromptFilesService { get; set; } = default!;
    [Inject] protected MarkdownRenderer MarkdownRenderer { get; set; } = default!;
    [Inject] protected IJSRuntime JS { get; set; } = default!;

    private string _renderedGuideHtml = string.Empty;
    private string _renderedFaqHtml = string.Empty;
    private string _activeTab = "guide";
    private bool _isLoading = true;
    private ElementReference _markdownContainer;

    private string _activeHtml => _activeTab == "faq" ? _renderedFaqHtml : _renderedGuideHtml;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _isLoading = true;
            var ficheiros = PromptFilesService.GetPromptFiles(DocsFolder) ?? [];

            await LoadDocumentAsync(GuideFileBase, ficheiros, html => _renderedGuideHtml = html);
            await LoadDocumentAsync(FaqFileBase, ficheiros, html => _renderedFaqHtml = html);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao inicializar a página de ajuda.");
            await DialogService.ShowErrorAsync(L["Help.LoadError"]);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task LoadDocumentAsync(string baseName, IReadOnlyCollection<string> ficheiros, Action<string> assign)
    {
        var fileName = ResolveFileName(baseName, ficheiros);
        if (string.IsNullOrEmpty(fileName))
        {
            assign(string.Empty);
            return;
        }

        try
        {
            var content = await PromptFilesService.GetPromptFileContentAsync(fileName, DocsFolder);
            assign(content is null ? string.Empty : MarkdownRenderer.Render(content));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Erro ao obter o documento de ajuda: {File}", fileName);
            assign(string.Empty);
        }
    }

    /// <summary>
    /// Escolhe o ficheiro conforme o idioma da UI (cookie PT/EN),
    /// com fallback para o ficheiro base quando a versão localizada não existe.
    /// </summary>
    private static string? ResolveFileName(string baseName, IReadOnlyCollection<string> ficheiros)
    {
        var codigo = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();

        IEnumerable<string> candidatos = codigo == "pt"
            ? [$"{baseName}.md"]
            : [$"{baseName}.{codigo}.md", $"{baseName}.md"];

        return candidatos.FirstOrDefault(c => ficheiros.Contains(c, StringComparer.OrdinalIgnoreCase));
    }

    private void SelectTab(string tab)
    {
        if (_activeTab == tab) return;
        _activeTab = tab;
        _ = ScrollToTopAsync();
    }

    private async Task ScrollToTopAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("scrollElementToTop", _markdownContainer);
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Não foi possível fazer scroll ao topo da ajuda.");
        }
    }
}
