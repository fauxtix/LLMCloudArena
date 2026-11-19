namespace LLMLocalCloudArena.Models.DTO
{
    public class CloudChatPayload
    {
        /// <summary>
        /// Limite fixo de tokens de output pedido ao provider. Valor único, igual para todos os
        /// modelos, para que respostas longas venham completas (sem cortar a meio) e o benchmark
        /// permaneça comparável entre modelos.
        /// </summary>
        public const int DefaultMaxTokens = 4096;

        [System.Text.Json.Serialization.JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonIgnore]
        public string Provider { get; set; } = string.Empty;

        [System.Text.Json.Serialization.JsonPropertyName("messages")]
        public List<CloudChatMessage> Messages { get; set; } = new();

        [System.Text.Json.Serialization.JsonPropertyName("stream")]
        public bool Stream { get; set; } = true;

        [System.Text.Json.Serialization.JsonPropertyName("temperature")]
        public double Temperature { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("max_tokens")]
        public int? MaxTokens { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public bool EnableReasoning { get; set; }
    }
}
