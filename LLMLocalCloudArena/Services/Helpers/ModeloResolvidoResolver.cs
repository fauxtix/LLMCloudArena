namespace LLMLocalCloudArena.Services.Helpers;

/// <summary>
/// Determina o modelo efetivamente usado numa resposta quando há ambiguidade
/// (router OpenRouter / fallback entre modelos). Devolve NULL quando o modelo
/// gravado em <c>NomeModelo</c> já identifica o modelo real sem ambiguidade
/// (modelo específico usado diretamente, ou Gemini sem fallback).
/// </summary>
public static class ModeloResolvidoResolver
{
    public static string? Resolver(string? nomeModelo, string? realServedModel)
    {
        if (string.IsNullOrWhiteSpace(realServedModel))
            return null;

        if (string.Equals(nomeModelo, realServedModel, StringComparison.OrdinalIgnoreCase))
            return null;

        return realServedModel;
    }
}
