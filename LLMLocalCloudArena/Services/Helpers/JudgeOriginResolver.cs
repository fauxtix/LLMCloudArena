using Microsoft.Extensions.Localization;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services.Implementations.Services;

namespace LLMLocalCloudArena.Services.Helpers;

public static class JudgeOriginResolver
{
    public const string Gemini = "gemini";
    public const string OpenRouter = "openrouter";
    public const string Externo = "externo";

    public static bool TemConteudo(string? feedback, float? notaGlobal)
        => !string.IsNullOrWhiteSpace(feedback) || notaGlobal.HasValue;

    public static string? Normalizar(string? origem)
        => origem is Gemini or OpenRouter or Externo ? origem : null;

    public static string? CalcularOrigemSlot(
        bool temConteudoAgora,
        bool temConteudoNaAbertura,
        string? origemGravada)
    {
        if (!temConteudoAgora) return null;

        var gravada = Normalizar(origemGravada);
        if (gravada != null) return gravada;

        if (temConteudoNaAbertura) return null;

        return Externo;
    }
}

public static class JudgeLabelResolver
{
    public static string Rotulo(IStringLocalizer<SharedResources> L, string? origem, bool temConteudo, bool primeiroSlot)
        => Rotulo(L, origem, temConteudo, primeiroSlot, null, null);

    public static string Rotulo(
        IStringLocalizer<SharedResources> L,
        string? origem,
        bool temConteudo,
        bool primeiroSlot,
        string? nomeSlot1,
        string? nomeSlot2)
        => JudgeOriginResolver.Normalizar(origem) switch
        {
            JudgeOriginResolver.Gemini => L["Evaluation.JudgeGemini"].Value,
            JudgeOriginResolver.OpenRouter => L["Evaluation.JudgeOpenRouter"].Value,
            JudgeOriginResolver.Externo => NomeConfigurado(primeiroSlot ? nomeSlot1 : nomeSlot2)
                ?? (primeiroSlot ? JudgeNameService.DefaultName1 : JudgeNameService.DefaultName2),
            // Registos antigos sem origem: não assumir Gemini/OpenRouter (os juízes
            // externos são configurados por nome). Usa o nome configurado atual.
            _ => temConteudo
                ? NomeConfigurado(primeiroSlot ? nomeSlot1 : nomeSlot2)
                  ?? (primeiroSlot ? JudgeNameService.DefaultName1 : JudgeNameService.DefaultName2)
                : L["Evaluation.NoResponse"].Value
        };

    private static string? NomeConfigurado(string? nome)
        => string.IsNullOrWhiteSpace(nome) ? null : nome.Trim();

    public static bool SemResposta(string? origem, bool temConteudo)
        => JudgeOriginResolver.Normalizar(origem) is null && !temConteudo;
}