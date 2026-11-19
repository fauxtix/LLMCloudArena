namespace LLMLocalCloudArena.Services.Helpers;

public static class JudgeConflictDetector
{
    private static readonly string[] PalavrasSuspeitas = { "gemini", "openrouter" };

    public static bool EhSuspeito(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return false;

        return PalavrasSuspeitas.Any(p =>
            nome.Contains(p, StringComparison.OrdinalIgnoreCase));
    }
}