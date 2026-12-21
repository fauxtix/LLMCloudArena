using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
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
    private const string DocsRepositoryPath = "LLMLocalCloudArena/Docs/";
    private const string RepositoryBlobBaseUrl = "https://github.com/fauxtix/LLMCloudArena/blob/master/";

    private static readonly Regex HrefRegex = new("href=\"(?<href>[^\"]*)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);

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
    private DotNetObjectReference<Ajuda>? _dotNetRef;

    private string _activeHtml => _activeTab == "faq" ? _renderedFaqHtml : _renderedGuideHtml;

    protected override async Task OnInitializedAsync()
    {
        _activeTab = GetRequestedTab() ?? "guide";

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

    protected override void OnParametersSet()
    {
        var tab = GetRequestedTab();
        if (tab is not null) _activeTab = tab;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;

        try
        {
            _dotNetRef = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("ajudaInterop.register", _dotNetRef);
        }
        catch (Exception ex)
        {
            Logger.LogDebug(ex, "Não foi possível registar a interceção de links da ajuda.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("ajudaInterop.unregister");
        }
        catch (Exception)
        {
            // A ligação JS pode já estar terminada durante o dispose do circuito.
        }

        _dotNetRef?.Dispose();
    }

    [JSInvokable]
    public void SelectTabFromJs(string tab)
    {
        var normalized = NormalizeTab(tab);
        if (normalized is null) return;

        SelectTab(normalized);
        StateHasChanged();
    }

    private string? GetRequestedTab()
    {
        if (!Uri.TryCreate(NavigationManager.Uri, UriKind.Absolute, out var uri)) return null;

        var query = uri.Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (!string.Equals(Uri.UnescapeDataString(parts[0]), "tab", StringComparison.OrdinalIgnoreCase)) continue;

            var value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
            return NormalizeTab(value);
        }

        return null;
    }

    private static string? NormalizeTab(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "faq" => "faq",
            "guide" or "guia" => "guide",
            _ => null
        };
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
            assign(content is null ? string.Empty : RewriteLinks(MarkdownRenderer.Render(content)));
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

    /// <summary>
    /// Reescreve os links Markdown para funcionarem dentro da página /ajuda:
    /// FAQ e Guia do Utilizador alternam o separador na própria app;
    /// restantes documentos relativos abrem no repositório GitHub (novo separador).
    /// </summary>
    internal static string RewriteLinks(string html)
    {
        if (string.IsNullOrEmpty(html)) return html;

        return HrefRegex.Replace(html, match =>
        {
            var rawHref = match.Groups["href"].Value;
            var href = WebUtility.HtmlDecode(rawHref).Trim();

            if (string.IsNullOrWhiteSpace(href) ||
                href.StartsWith('#') ||
                href.StartsWith('/') ||
                href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                href.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
            {
                return match.Value;
            }

            if (Uri.TryCreate(href, UriKind.Absolute, out _))
            {
                return $"href=\"{rawHref}\" target=\"_blank\" rel=\"noopener noreferrer\"";
            }

            var hashIndex = href.IndexOf('#');
            var pathPart = hashIndex >= 0 ? href[..hashIndex] : href;
            var anchor = hashIndex >= 0 ? href[hashIndex..] : string.Empty;

            if (string.IsNullOrWhiteSpace(pathPart) ||
                !pathPart.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                return match.Value;
            }

            var fileName = Path.GetFileName(pathPart);
            if (IsDocFile(fileName, FaqFileBase))
            {
                return "href=\"/ajuda?tab=faq\"";
            }

            if (IsDocFile(fileName, GuideFileBase))
            {
                return "href=\"/ajuda?tab=guide\"";
            }

            var resolvedPath = NormalizeRepoPath(DocsRepositoryPath + pathPart);
            var url = RepositoryBlobBaseUrl + resolvedPath + anchor;
            return $"href=\"{WebUtility.HtmlEncode(url)}\" target=\"_blank\" rel=\"noopener noreferrer\"";
        });
    }

    private static bool IsDocFile(string fileName, string baseName)
    {
        return fileName.Equals($"{baseName}.md", StringComparison.OrdinalIgnoreCase) ||
               fileName.Equals($"{baseName}.en.md", StringComparison.OrdinalIgnoreCase);
    }

    internal static string NormalizeRepoPath(string path)
    {
        var parts = new List<string>();
        foreach (var segment in path.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (segment == ".") continue;
            if (segment == "..")
            {
                if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
                continue;
            }

            parts.Add(segment);
        }

        return string.Join('/', parts);
    }

    private void SelectTab(string tab)
    {
        if (_activeTab == tab) return;
        _activeTab = tab;
        NavigationManager.NavigateTo($"/ajuda?tab={tab}", replace: true);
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
