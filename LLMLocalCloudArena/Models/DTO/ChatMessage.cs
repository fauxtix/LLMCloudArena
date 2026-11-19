namespace LLMLocalCloudArena.Models.DTO
{
    public class ChatMessage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string User { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public bool IsCurrentUser { get; set; }
        public string? ElapsedTime { get; set; }
        public double TimeToFirstChunkMs { get; set; }
        public string? AttemptingModel { get; set; }
        public bool AllAttemptsFailed { get; set; }
        public int? AttemptedModelsCount { get; set; }
        public double Temperature { get; set; }
        public string? Reasoning { get; set; }
        public string? Summary { get; set; }
        public string? LanguageWarning { get; set; }
        public string? ModelName { get; set; }
        public string? RealModelName { get; set; }
        public string? Provider { get; set; }
        public bool IsError { get; set; }
        public bool IsSystem { get; set; }
    }
}
