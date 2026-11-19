using System.Globalization;
using LLMLocalCloudArena.Resources;
using Microsoft.Extensions.Localization;

namespace LLMLocalCloudArena.Services.Helpers;

public class ReadmeService(ILogger<ReadmeService> logger, HttpClient http, IStringLocalizer<SharedResources> L)
{
    private const string RepositoryBaseUrl = "https://raw.githubusercontent.com/fauxtix/LocalLLMCloudArena/master";

    public async Task<string> LoadReadmeAsync(CancellationToken cancellationToken = default)
    {
        var fileName = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en"
            ? "README.en.md"
            : "README.md";

        try
        {
            return await http.GetStringAsync($"{RepositoryBaseUrl}/{fileName}", cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao carregar o README do GitHub: {File}", fileName);
            return L["Readme.LoadError"] + Environment.NewLine + L["Readme.LoadErrorHint"];
        }
    }
}
