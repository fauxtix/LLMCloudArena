using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;

namespace LLMLocalCloudArena.Services.Implementations.Services;

public class JudgeNameService : IJudgeNameService
{
    public const string ChaveNome1 = "Judge:Name1";
    public const string ChaveNome2 = "Judge:Name2";

    public const string DefaultName1 = "ChatGPT";
    public const string DefaultName2 = "Grok";

    private readonly ISettingsRepository _settings;

    public JudgeNameService(ISettingsRepository settings)
    {
        _settings = settings;
    }

    public async Task<string> GetName1Async() => await LerNomeAsync(ChaveNome1, DefaultName1);

    public async Task<string> GetName2Async() => await LerNomeAsync(ChaveNome2, DefaultName2);

    private async Task<string> LerNomeAsync(string chave, string defaultNome)
    {
        try
        {
            var valor = await _settings.GetValueAsync(chave);
            return string.IsNullOrWhiteSpace(valor) ? defaultNome : valor.Trim();
        }
        catch
        {
            return defaultNome;
        }
    }
}