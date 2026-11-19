namespace LLMLocalCloudArena.Services
{
    /// <summary>
    /// Indica uma falha transitória do provider (ex: 429/503 ou erro de rede)
    /// que pode ser resolvida tentando outro modelo/provider.
    /// </summary>
    public sealed class CloudProviderTransientException : InvalidOperationException
    {
        public CloudProviderTransientException(string? message)
            : base(message)
        {
        }

        public CloudProviderTransientException(string? message, System.Exception? innerException)
            : base(message, innerException)
        {
        }
    }
}
