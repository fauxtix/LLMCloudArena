namespace LLMLocalCloudArena.Models.Entities
{
    public class BenchmarkResponse
    {
        public int Id { get; set; }
        public int PromptId { get; set; }
        public string NomeModelo { get; set; } = string.Empty;
        public string? ModeloResolvido { get; set; }
        public string TextoResposta { get; set; } = string.Empty;
        public double TempoProcessamento { get; set; }
        public double TokensPorSegundo { get; set; }
        public double TempoPuroMs { get; set; }
        public double TempoCargaMs { get; set; }
        public int TamanhoTokens { get; set; }
        public string? IdiomaSessao { get; set; }

        public float? Slot1Rating { get; set; }
        public string Slot1Feedback { get; set; } = string.Empty;
        public string Slot1Recommendation { get; set; } = string.Empty;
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

        public float? Slot2Rating { get; set; }
        public string Slot2Feedback { get; set; } = string.Empty;
        public string Slot2Recommendation { get; set; } = string.Empty;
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

        public string? Slot1Origem { get; set; }
        public string? Slot2Origem { get; set; }

        /// <summary>Nome configurado do juiz no momento em que o Slot 1 foi avaliado.</summary>
        public string? Slot1JuizNome { get; set; }

        /// <summary>Nome configurado do juiz no momento em que o Slot 2 foi avaliado.</summary>
        public string? Slot2JuizNome { get; set; }

        /// <summary>Data/hora (ISO 8601 UTC) em que o Slot 1 foi gravado.</summary>
        public string? Slot1AvaliadoEm { get; set; }

        /// <summary>Data/hora (ISO 8601 UTC) em que o Slot 2 foi gravado.</summary>
        public string? Slot2AvaliadoEm { get; set; }

        public bool TemModeloResolvido => !string.IsNullOrWhiteSpace(ModeloResolvido);

        public string TokensPorSegundoFormatado => TokensPorSegundo.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);

        public string TempoPuroFormatado =>
            TimeSpan.FromMilliseconds(TempoPuroMs).ToString(@"m\:ss");

        public string TempoProcessamentoDisplay =>
            TimeSpan.FromMilliseconds(TempoProcessamento).ToString(@"hh\:mm\:ss");

        public string TempoProcessamentoCurtoFormatado
        {
            get
            {
                var totalSegundos = TempoProcessamento / 1000.0;
                return totalSegundos < 10
                    ? $"{totalSegundos:F2}s"
                    : $"{totalSegundos:F1}s";
            }
        }
    }
}
