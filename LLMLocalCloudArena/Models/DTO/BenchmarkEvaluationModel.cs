namespace LLMLocalCloudArena.Models.DTO;

public class BenchmarkEvaluationModel
{
    public int Id { get; set; }
    public int PromptId { get; set; }
    public int ResponseId { get; set; }
    public DateTime DataCriacao { get; set; }
    public string NomeModelo { get; set; } = string.Empty;
    public string? ModeloResolvido { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public string TextoPrompt { get; set; } = string.Empty;
    public double Temperatura { get; set; } = 0;
    public double TempoProcessamento { get; set; }

    public double TokensPorSegundo { get; set; }
    public double TempoPuroMs { get; set; }
    public double TempoCargaMs { get; set; }
    public int TamanhoTokens { get; set; }

    public float? Slot1Rating { get; set; }
    public float? Slot2Rating { get; set; }

    public int? Slot1FactualRating { get; set; }
    public int? Slot1FormattingRating { get; set; }
    public int? Slot1ComplianceRating { get; set; }
    public int? Slot1RelevanceRating { get; set; }
    public int? Slot1ToneRating { get; set; }
    public int? Slot1ConcisenessRating { get; set; }
    public int? Slot1ClarityRating { get; set; }
    public int? Slot1ReadabilityRating { get; set; }
    public int? Slot1HaloEffectRating { get; set; }
    public int? Slot1SafetyRating { get; set; }
    public int? Slot1LanguageConsistencyRating { get; set; }
    public int? Slot1LoopDetectionRating { get; set; }
    public int? Slot1RefusalHandled { get; set; }

    public int? Slot2FactualRating { get; set; }
    public int? Slot2FormattingRating { get; set; }
    public int? Slot2ComplianceRating { get; set; }
    public int? Slot2RelevanceRating { get; set; }
    public int? Slot2ToneRating { get; set; }
    public int? Slot2ConcisenessRating { get; set; }
    public int? Slot2ClarityRating { get; set; }
    public int? Slot2ReadabilityRating { get; set; }
    public int? Slot2HaloEffectRating { get; set; }
    public int? Slot2SafetyRating { get; set; }
    public int? Slot2LanguageConsistencyRating { get; set; }
    public int? Slot2LoopDetectionRating { get; set; }
    public int? Slot2RefusalHandled { get; set; }

    public string Slot1Feedback { get; set; } = string.Empty;
    public string Slot1Recommendation { get; set; } = string.Empty;
    public string Slot2Feedback { get; set; } = string.Empty;
    public string Slot2Recommendation { get; set; } = string.Empty;

    public string? Slot1Origem { get; set; }
    public string? Slot2Origem { get; set; }

    /// <summary>Nome do juiz gravado no momento da avaliação (snapshot histórico).</summary>
    public string? Slot1JuizNome { get; set; }
    public string? Slot2JuizNome { get; set; }

    public string TempoPuroFormatado
    {
        get
        {
            var ts = TimeSpan.FromMilliseconds(TempoPuroMs);
            return $"{(int)ts.TotalMinutes}:{ts.Seconds:D2}";
        }
    }

    public string TempoCargaFormatado
    {
        get
        {
            if (TempoCargaMs <= 0) return "n/d";
            var ts = TimeSpan.FromMilliseconds(TempoCargaMs);
            return $"{(int)ts.TotalMinutes}:{ts.Seconds:D2}";
        }
    }

    public string DataCriacaoFormatada =>
        DataCriacao.ToString("dd/MM/yyyy HH:mm");

    public string NomeModeloDisplay =>
        string.IsNullOrWhiteSpace(ModeloResolvido)
            ? NomeModelo
            : $"{NomeModelo} ({ModeloResolvido})";
}
