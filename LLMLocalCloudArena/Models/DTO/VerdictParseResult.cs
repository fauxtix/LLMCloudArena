using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Models.DTO;

/// <summary>
/// Resultado da análise de um veredicto colado no cockpit de avaliação.
/// Inclui o parse, a cobertura das métricas e eventuais notas de língua.
/// </summary>
public sealed class VerdictParseResult
{
    public ParsedEvaluationResult Parsed { get; init; } = new();

    public ScoreCalculator.ScoreCoverage Coverage { get; init; } = new(0, 0, Array.Empty<string>(), null);

    /// <summary>Nota adicional gerada pelo guarda de língua local (idioma detetado/mistura).</summary>
    public string? LanguageNote { get; init; }

    /// <summary>Indica se o texto continha marcadores reconhecíveis (ex.: FACTUAL_SCORE:).</summary>
    public bool HasVerdictMarkers { get; init; }

    /// <summary>Mensagem de erro de leitura, quando aplicável.</summary>
    public string? Error { get; init; }
}
