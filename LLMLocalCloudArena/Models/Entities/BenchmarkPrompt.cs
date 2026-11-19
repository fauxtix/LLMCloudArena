namespace LLMLocalCloudArena.Models.Entities
{
    public class BenchmarkPrompt
    {
        public int Id { get; set; }
        public string Descricao { get; set; } = string.Empty;
        public string TextoPrompt { get; set; } = string.Empty;
        public DateTime DataCriacao { get; set; }
        public double Temperatura { get; set; } = 0;

        public List<BenchmarkResponse> Answers { get; set; } = new();

        public string DataCriacaoFormatada => DataCriacao.ToLocalTime().ToString("g");
    }
}
