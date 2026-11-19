namespace LLMLocalCloudArena.Services.Helpers
{
    public static class OpenRouterHelper
    {
        public static string ExtrairAnoTreino(string descricao)
        {
            if (string.IsNullOrWhiteSpace(descricao)) return "Desconhecido";

            // Procura por anos válidos no formato 202X ou 203X no texto
            var match = System.Text.RegularExpressions.Regex.Match(descricao, @"\b20[2-3]\d\b");

            return match.Success ? match.Value : "Ver descrição";
        }
    }
}
