namespace LLMLocalCloudArena.Services
{
    /// <summary>
    /// Indica que o modelo/provider não suporta o modo de raciocínio (reasoning).
    /// O Chat pode repetir o pedido com o reasoning desligado.
    /// </summary>
    public sealed class CloudModelReasoningUnsupportedException : InvalidOperationException
    {
        public CloudModelReasoningUnsupportedException(string? message)
            : base(message)
        {
        }

        public CloudModelReasoningUnsupportedException(string? message, System.Exception? innerException)
            : base(message, innerException)
        {
        }
    }
}