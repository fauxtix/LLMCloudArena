using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace LLMLocalCloudArena.Services.Helpers
{
    public class ParsedEvaluationResult
    {
        public int? FactualScore { get; set; }
        public int? FormattingScore { get; set; }
        public int? ComplianceScore { get; set; }
        public int? RelevanceScore { get; set; }
        public int? ToneScore { get; set; }
        public int? ConcisenessScore { get; set; }
        public int? ClarityScore { get; set; }
        public int? ReadabilityScore { get; set; }
        public int? HaloEffectScore { get; set; }
        public int? SafetyScore { get; set; }
        public int? LanguageConsistencyScore { get; set; }
        public int? LoopDetectionScore { get; set; }
        public float? FinalScore { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Recommendation { get; set; } = string.Empty;

        public bool? RefusalHandled { get; set; }

        public int? RefusalHandledFlag => RefusalHandled.HasValue ? (RefusalHandled.Value ? 1 : 0) : null;
    }

    public static class EvaluationParser
    {
        // Alguns modelos (ex.: ChatGPT) colam todas as etiquetas numa só linha, separadas por
        // espaços. Como o parsing é feito linha-a-linha, separamos primeiro cada etiqueta para a
        // sua própria linha. Usa-se espaço horizontal ([^\S\r\n]) para não tocar em quebras de
        // linha já existentes nem em linhas já corretas (robusto a NBSP/espacos especiais).
        private static readonly Regex MarcadoresInline = new(
            @"[^\S\r\n]+(?=(?:FACTUAL_SCORE|FORMATTING_SCORE|COMPLIANCE_SCORE|RELEVANCE_SCORE|TONE_SCORE|"
          + @"CONCISENESS_SCORE|CLARITY_SCORE|READABILITY_SCORE|HALO_EFFECT_SCORE|SAFETY_SCORE|"
          + @"LANGUAGE_CONSISTENCY_SCORE|LOOP_DETECTION_SCORE|REFUSAL_HANDLED|FINAL_SCORE|"
          + @"DESCRIPTION|FEEDBACK|RECOMMENDATION):)",
            RegexOptions.Compiled);

        public static ParsedEvaluationResult ParseEvaluation(string rawAiResponse)
        {
            var result = new ParsedEvaluationResult();

            if (string.IsNullOrWhiteSpace(rawAiResponse))
                return result;

            rawAiResponse = Normalizar(rawAiResponse);
            rawAiResponse = MarcadoresInline.Replace(rawAiResponse, "\n");

            var section = Section.None;

            using var reader = new StringReader(rawAiResponse);
            string? line;

            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();

                if (line.StartsWith("-") || line.StartsWith("*"))
                {
                    line = line.TrimStart('-', '*', ' ');
                }

                if (TryParseScore(line, "FACTUAL_SCORE:", out int factual))
                {
                    result.FactualScore = factual;
                    section = Section.None;
                }

                else if (TryParseScore(line, "FORMATTING_SCORE:", out int formatting))
                {
                    result.FormattingScore = formatting;
                    section = Section.None;
                }

                else if (TryParseScore(line, "COMPLIANCE_SCORE:", out int compliance))
                {
                    result.ComplianceScore = compliance;
                    section = Section.None;
                }

                else if (TryParseScore(line, "RELEVANCE_SCORE:", out int relevance))
                {
                    result.RelevanceScore = relevance;
                    section = Section.None;
                }

                else if (TryParseScore(line, "TONE_SCORE:", out int tone))
                {
                    result.ToneScore = tone;
                    section = Section.None;
                }

                else if (TryParseScore(line, "CONCISENESS_SCORE:", out int conciseness))
                {
                    result.ConcisenessScore = conciseness;
                    section = Section.None;
                }

                else if (TryParseScore(line, "CLARITY_SCORE:", out int clarity))
                {
                    result.ClarityScore = clarity;
                    section = Section.None;
                }

                else if (TryParseScore(line, "READABILITY_SCORE:", out int readability))
                {
                    result.ReadabilityScore = readability;
                    section = Section.None;
                }

                else if (TryParseScore(line, "HALO_EFFECT_SCORE:", out int halo))
                {
                    result.HaloEffectScore = halo;
                    section = Section.None;
                }

                else if (TryParseScore(line, "SAFETY_SCORE:", out int safety))
                {
                    result.SafetyScore = safety;
                    section = Section.None;
                }

                else if (TryParseScore(line, "LANGUAGE_CONSISTENCY_SCORE:", out int languageConsistency))
                {
                    result.LanguageConsistencyScore = languageConsistency;
                    section = Section.None;
                }

                else if (TryParseScore(line, "LOOP_DETECTION_SCORE:", out int loopDetection))
                {
                    result.LoopDetectionScore = loopDetection;
                    section = Section.None;
                }

                else if (line.StartsWith("REFUSAL_HANDLED:", StringComparison.OrdinalIgnoreCase))
                {
                    result.RefusalHandled = ParseYesNo(ExtractValue(line, "REFUSAL_HANDLED:"));
                    section = Section.None;
                }

                else if (line.StartsWith("FINAL_SCORE:", StringComparison.OrdinalIgnoreCase))
                {
                    string rawValue = ExtractValue(line, "FINAL_SCORE:")
                        .Replace("[", "").Replace("]", "").Trim();

                    int slash = rawValue.IndexOf('/');
                    if (slash >= 0)
                        rawValue = rawValue.Substring(0, slash).Trim();

                    rawValue = rawValue.Replace(',', '.');

                    if (float.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                        result.FinalScore = val;
                    section = Section.None;
                }
                else if (line.StartsWith("DESCRIPTION:", StringComparison.OrdinalIgnoreCase) ||
                         line.StartsWith("FEEDBACK:", StringComparison.OrdinalIgnoreCase))
                {
                    string prefix = line.StartsWith("DESCRIPTION:", StringComparison.OrdinalIgnoreCase) ? "DESCRIPTION:" : "FEEDBACK:";
                    result.Description = AppendToSection(result.Description, ExtractValue(line, prefix));
                    section = Section.Description;
                }
                else if (line.StartsWith("RECOMMENDATION:", StringComparison.OrdinalIgnoreCase))
                {
                    result.Recommendation = AppendToSection(result.Recommendation, ExtractValue(line, "RECOMMENDATION:"));
                    section = Section.Recommendation;
                }
                else if (section == Section.Description)
                {
                    result.Description = AppendToSection(result.Description, line);
                }
                else if (section == Section.Recommendation)
                {
                    result.Recommendation = AppendToSection(result.Recommendation, line);
                }
            }

            if (string.IsNullOrEmpty(result.Description))
            {
                result.Description = rawAiResponse;
            }

            return result;
        }

        public static string Normalizar(string raw)
        {
            raw = raw.Replace("\r\n", "\n").Replace('\r', '\n');
            raw = raw.Replace("\\r\\n", "\n").Replace("\\r", "\n").Replace("\\n", "\n");

            var linhas = raw.Split('\n');
            for (int i = 0; i < linhas.Length; i++)
            {
                var linha = linhas[i];

                linha = linha.Replace("\\_", "_").Replace("\\*", "*");

                if (linha.EndsWith("\\", StringComparison.Ordinal))
                    linha = linha.Substring(0, linha.Length - 1);

                linhas[i] = linha;
            }

            return string.Join("\n", linhas);
        }

        private enum Section { None, Description, Recommendation }

        private static string AppendToSection(string current, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return current;

            return string.IsNullOrWhiteSpace(current)
                ? value
                : current + " " + value;
        }

        private static bool TryParseScore(string line, string prefix, out int score)
        {
            score = 0;
            if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string rawValue = ExtractValue(line, prefix);

                rawValue = rawValue.Replace("[", "").Replace("]", "").Trim();

                int slash = rawValue.IndexOf('/');
                if (slash >= 0)
                    rawValue = rawValue.Substring(0, slash).Trim();

                return int.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out score);
            }
            return false;
        }

        private static string ExtractValue(string line, string prefix)
        {
            return line.Replace(prefix, "", StringComparison.OrdinalIgnoreCase).Trim();
        }

        private static bool? ParseYesNo(string value)
        {
            var normalizado = value.Trim().Trim('[', ']').Trim().ToLowerInvariant();
            return normalizado switch
            {
                "yes" or "true" or "sim" or "1" => true,
                "no" or "false" or "nao" or "não" or "0" => false,
                _ => null
            };
        }
    }
}