using System.Globalization;
using System.Text.RegularExpressions;

namespace LLMLocalCloudArena.Services.Helpers
{
    public static partial class JudgeLanguageGuard
    {
        [GeneratedRegex(@"\(([a-zA-Z]{2})-")]
        private static partial Regex RegexCodigoIdioma();

        public const int ScoreMaximoComMismatch = 2;

        public const int ScoreMaximoComMistura = 3;

        public static string CodigoEsperado(string? idiomaSessao)
        {
            if (!string.IsNullOrWhiteSpace(idiomaSessao))
            {
                var match = RegexCodigoIdioma().Match(idiomaSessao);
                if (match.Success)
                    return match.Groups[1].Value.ToLowerInvariant();
            }

            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        }

        public static bool DeveCapar(string? textoResposta, string? idiomaSessao, out DetectedLanguage detetado)
        {
            detetado = ResponseLanguageChecker.Detect(textoResposta);
            return ResponseLanguageChecker.IsMismatch(detetado, CodigoEsperado(idiomaSessao));
        }

        public static bool DeveCaparPorMistura(string? textoResposta, string? idiomaSessao)
        {
            var codigoEsperado = CodigoEsperado(idiomaSessao);
            var dominanteEsperado = codigoEsperado.Equals("en", StringComparison.OrdinalIgnoreCase)
                ? DetectedLanguage.English
                : DetectedLanguage.Portuguese;

            if (ResponseLanguageChecker.Detect(textoResposta) != dominanteEsperado)
                return false;

            return ResponseLanguageChecker.ContemMisturaSignificativa(textoResposta, codigoEsperado, out _);
        }

        public static int Capar(int? scoreJuiz) => Math.Min(scoreJuiz ?? 5, ScoreMaximoComMismatch);

        public static int Capar(int? scoreJuiz, int maximo) => Math.Min(scoreJuiz ?? 5, maximo);

        public static int CaparMistura(int? scoreJuiz) => Math.Min(scoreJuiz ?? 5, ScoreMaximoComMistura);
    }
}