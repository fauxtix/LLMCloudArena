using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.PromptTemplates;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace LLMLocalCloudArena.Services.Implementations.Services;

/// <summary>
/// Lógica partilhada do cockpit de avaliação: construir o prompt de auditoria,
/// interpretar/validar o veredicto colado e aplicá-lo à resposta antes de gravar.
/// Não chama juízes externos — o utilizador continua a copiar/colar entre a app e as abas.
/// </summary>
public sealed class EvaluationCockpitService
{
    private readonly IBenchmarkRepository _benchmarkRepository;
    private readonly EvaluatePromptTemplate _template;
    private readonly IOpenRouterCatalogService _openRouterCatalog;
    private readonly IGeminiCatalogService _geminiCatalog;
    private readonly JudgeScoreWeights _pesos;
    private readonly IMemoryCache _cache;
    private readonly ILogger<EvaluationCockpitService> _logger;

    private const string OpenRouterCacheKey = "Cockpit:OpenRouterCatalog";
    private const string GeminiCacheKey = "Cockpit:GeminiCatalog";
    private static readonly TimeSpan CatalogCacheTtl = TimeSpan.FromMinutes(30);

    public EvaluationCockpitService(
        IBenchmarkRepository benchmarkRepository,
        EvaluatePromptTemplate template,
        IOpenRouterCatalogService openRouterCatalog,
        IGeminiCatalogService geminiCatalog,
        IOptions<JudgeScoreWeights> pesos,
        IMemoryCache cache,
        ILogger<EvaluationCockpitService> logger)
    {
        _benchmarkRepository = benchmarkRepository;
        _template = template;
        _openRouterCatalog = openRouterCatalog;
        _geminiCatalog = geminiCatalog;
        _pesos = pesos?.Value ?? new JudgeScoreWeights();
        _cache = cache;
        _logger = logger;
    }

    public Task<List<BenchmarkPrompt>> GetPromptsAsync() => _benchmarkRepository.GetAllBenchmarksAsync();

    /// <summary>
    /// Constrói o prompt de auditoria para uma resposta. O ano de treino é resolvido
    /// a partir do modelo realmente servido (ModeloResolvido), do catálogo OpenRouter
    /// e do catálogo Gemini — em vez de assumir sempre o catálogo OpenRouter.
    /// </summary>
    public async Task<string> BuildAuditPromptAsync(BenchmarkResponse response, string promptText, CancellationToken cancellationToken = default)
    {
        var openRouterModels = new List<OpenRouterCatalogModel>();
        var geminiModels = new List<GeminiCatalogModel>();

        try
        {
            openRouterModels = await _cache.GetOrCreateAsync(OpenRouterCacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CatalogCacheTtl;
                return await _openRouterCatalog.GetAllModelsAsync(cancellationToken);
            }) ?? new List<OpenRouterCatalogModel>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Não foi possível obter o catálogo OpenRouter para o ano de treino.");
        }

        try
        {
            geminiModels = await _cache.GetOrCreateAsync(GeminiCacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CatalogCacheTtl;
                return (await _geminiCatalog.GetChatModelsAsync(cancellationToken)).ToList();
            }) ?? new List<GeminiCatalogModel>();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Não foi possível obter o catálogo Gemini para o ano de treino.");
        }

        string anoTreino = TrainingYearResolver.Resolve(
            response.NomeModelo,
            response.ModeloResolvido,
            openRouterModels,
            geminiModels);

        string modelName = string.IsNullOrWhiteSpace(response.ModeloResolvido)
            ? response.NomeModelo
            : response.ModeloResolvido;

        return await _template.EvaluationCopyPromptAsync(
            promptText,
            response.TextoResposta,
            anoTreino,
            modelName,
            expectedLanguage: response.IdiomaSessao);
    }

    /// <summary>
    /// Interpreta o texto colado. Se o texto não tiver marcadores de veredicto,
    /// fica disponível como feedback simples (tal como no diálogo antigo).
    /// </summary>
    public VerdictParseResult ParseVerdict(string? rawText, BenchmarkResponse response)
    {
        string raw = EvaluationParser.Normalizar(rawText ?? string.Empty);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new VerdictParseResult { Error = "empty" };
        }

        bool hasMarkers = raw.Contains("FACTUAL_SCORE:", StringComparison.OrdinalIgnoreCase);
        var parsed = EvaluationParser.ParseEvaluation(raw);

        if (!hasMarkers)
        {
            parsed.Description = raw;
            return new VerdictParseResult
            {
                Parsed = parsed,
                Coverage = ScoreCalculator.MedirCobertura(null, _pesos),
                HasVerdictMarkers = false
            };
        }

        string? languageNote = AplicarGuardaIdiomaLocal(parsed, response);
        var input = ToInput(parsed);
        var coverage = ScoreCalculator.MedirCobertura(input, _pesos, parsed.RefusalHandled);

        return new VerdictParseResult
        {
            Parsed = parsed,
            Coverage = coverage,
            LanguageNote = languageNote,
            HasVerdictMarkers = true
        };
    }

    /// <summary>
    /// Aplica o veredicto a um dos slots da resposta, incluindo o snapshot do nome
    /// do juiz e a data/hora de gravação. Não persiste; chama <see cref="SaveAsync"/> depois.
    /// </summary>
    public void ApplyVerdict(BenchmarkResponse response, int slot, VerdictParseResult result, string judgeName)
    {
        var parsed = result.Parsed;
        float? finalScore = parsed.FinalScore ?? (float?)result.Coverage.Score;
        string feedback = parsed.Description;
        string recommendation = CombinarComNotaIdioma(result.LanguageNote, parsed.Recommendation);
        string agora = DateTime.UtcNow.ToString("o");
        string juiz = (judgeName ?? string.Empty).Trim();

        if (slot == 1)
        {
            response.Slot1Origem = JudgeOriginResolver.Externo;
            response.Slot1FactualRating = parsed.FactualScore;
            response.Slot1FormattingRating = parsed.FormattingScore;
            response.Slot1ComplianceRating = parsed.ComplianceScore;
            response.Slot1RelevanceRating = parsed.RelevanceScore;
            response.Slot1ToneRating = parsed.ToneScore;
            response.Slot1ConcisenessRating = parsed.ConcisenessScore;
            response.Slot1ClarityRating = parsed.ClarityScore;
            response.Slot1ReadabilityRating = parsed.ReadabilityScore;
            response.Slot1HaloEffectRating = parsed.HaloEffectScore;
            response.Slot1SafetyRating = parsed.SafetyScore;
            response.Slot1LanguageConsistencyRating = parsed.LanguageConsistencyScore;
            response.Slot1LoopDetectionRating = parsed.LoopDetectionScore;
            response.Slot1RefusalHandled = parsed.RefusalHandledFlag;
            response.Slot1Rating = finalScore;
            response.Slot1Feedback = feedback;
            response.Slot1Recommendation = recommendation;
            response.Slot1JuizNome = juiz;
            response.Slot1AvaliadoEm = agora;
        }
        else
        {
            response.Slot2Origem = JudgeOriginResolver.Externo;
            response.Slot2FactualRating = parsed.FactualScore;
            response.Slot2FormattingRating = parsed.FormattingScore;
            response.Slot2ComplianceRating = parsed.ComplianceScore;
            response.Slot2RelevanceRating = parsed.RelevanceScore;
            response.Slot2ToneRating = parsed.ToneScore;
            response.Slot2ConcisenessRating = parsed.ConcisenessScore;
            response.Slot2ClarityRating = parsed.ClarityScore;
            response.Slot2ReadabilityRating = parsed.ReadabilityScore;
            response.Slot2HaloEffectRating = parsed.HaloEffectScore;
            response.Slot2SafetyRating = parsed.SafetyScore;
            response.Slot2LanguageConsistencyRating = parsed.LanguageConsistencyScore;
            response.Slot2LoopDetectionRating = parsed.LoopDetectionScore;
            response.Slot2RefusalHandled = parsed.RefusalHandledFlag;
            response.Slot2Rating = finalScore;
            response.Slot2Feedback = feedback;
            response.Slot2Recommendation = recommendation;
            response.Slot2JuizNome = juiz;
            response.Slot2AvaliadoEm = agora;
        }
    }

    public Task<bool> SaveAsync(BenchmarkResponse response) => _benchmarkRepository.UpdateResponseEvaluationAsync(response);

    public static bool HasEvaluation(BenchmarkResponse response, int slot)
    {
        return slot == 1
            ? JudgeOriginResolver.TemConteudo(response.Slot1Feedback, response.Slot1Rating)
              || response.Slot1FactualRating.HasValue
            : JudgeOriginResolver.TemConteudo(response.Slot2Feedback, response.Slot2Rating)
              || response.Slot2FactualRating.HasValue;
    }

    public static JudgeScoreInput InputFrom(BenchmarkResponse response, int slot)
    {
        return slot == 1
            ? new JudgeScoreInput(
                response.Slot1FactualRating, response.Slot1FormattingRating, response.Slot1ComplianceRating,
                response.Slot1RelevanceRating, response.Slot1ToneRating, response.Slot1ConcisenessRating,
                response.Slot1ClarityRating, response.Slot1ReadabilityRating, response.Slot1HaloEffectRating,
                response.Slot1SafetyRating, response.Slot1LanguageConsistencyRating, response.Slot1LoopDetectionRating)
            : new JudgeScoreInput(
                response.Slot2FactualRating, response.Slot2FormattingRating, response.Slot2ComplianceRating,
                response.Slot2RelevanceRating, response.Slot2ToneRating, response.Slot2ConcisenessRating,
                response.Slot2ClarityRating, response.Slot2ReadabilityRating, response.Slot2HaloEffectRating,
                response.Slot2SafetyRating, response.Slot2LanguageConsistencyRating, response.Slot2LoopDetectionRating);
    }

    private static JudgeScoreInput ToInput(ParsedEvaluationResult parsed)
    {
        return new JudgeScoreInput(
            parsed.FactualScore, parsed.FormattingScore, parsed.ComplianceScore, parsed.RelevanceScore,
            parsed.ToneScore, parsed.ConcisenessScore, parsed.ClarityScore, parsed.ReadabilityScore,
            parsed.HaloEffectScore, parsed.SafetyScore, parsed.LanguageConsistencyScore, parsed.LoopDetectionScore);
    }

    private static string? AplicarGuardaIdiomaLocal(ParsedEvaluationResult parsed, BenchmarkResponse response)
    {
        if (JudgeLanguageGuard.DeveCapar(response.TextoResposta, response.IdiomaSessao, out var detetado))
        {
            parsed.LanguageConsistencyScore = JudgeLanguageGuard.Capar(parsed.LanguageConsistencyScore);

            string idiomaEsperado = string.IsNullOrWhiteSpace(response.IdiomaSessao)
                ? TargetLanguageResolver.GetTargetLanguage()
                : response.IdiomaSessao!;

            return $"[Idioma: detetado {NomeIdiomaDetetado(detetado)}, esperado {idiomaEsperado}]";
        }

        if (JudgeLanguageGuard.DeveCaparPorMistura(response.TextoResposta, response.IdiomaSessao))
        {
            parsed.LanguageConsistencyScore = JudgeLanguageGuard.CaparMistura(parsed.LanguageConsistencyScore);

            string idiomaEsperado = string.IsNullOrWhiteSpace(response.IdiomaSessao)
                ? TargetLanguageResolver.GetTargetLanguage()
                : response.IdiomaSessao!;
            string linguaIntrusa = JudgeLanguageGuard.CodigoEsperado(response.IdiomaSessao) == "pt"
                ? "English"
                : "Português";

            return $"[Mistura de línguas: detetado {linguaIntrusa} em {idiomaEsperado}]";
        }

        return null;
    }

    private static string NomeIdiomaDetetado(DetectedLanguage detetado)
        => detetado == DetectedLanguage.Portuguese ? "Português" : "English";

    private static string CombinarComNotaIdioma(string? notaIdioma, string? recomendacao)
    {
        if (string.IsNullOrWhiteSpace(notaIdioma)) return recomendacao ?? string.Empty;
        if (string.IsNullOrWhiteSpace(recomendacao)) return notaIdioma;
        return $"{notaIdioma} {recomendacao}";
    }
}
