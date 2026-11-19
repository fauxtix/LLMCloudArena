namespace LLMLocalCloudArena.Services;

public class PromptFilesService
{
    private readonly ILogger<PromptFilesService> _logger;
    private readonly IHostEnvironment _environment;
    private const string DefaultFolder = "Prompts";

    public PromptFilesService(ILogger<PromptFilesService> logger, IHostEnvironment environment) { _logger = logger; _environment = environment; }

    private string GetDirectory(string? folderName)
    {
        var folder = string.IsNullOrWhiteSpace(folderName) ? DefaultFolder : folderName;
        var sourceDir = Path.Combine(_environment.ContentRootPath, folder);
        if (Directory.Exists(sourceDir)) return sourceDir;
        return Path.Combine(AppContext.BaseDirectory, folder);
    }

    public List<string> GetPromptFiles(string? folderName = null)
    {
        var dir = GetDirectory(folderName);
        if (!Directory.Exists(dir)) return new List<string>();
        return [.. Directory.GetFiles(dir, "*.*").Where(f => f.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".md", StringComparison.OrdinalIgnoreCase)).Select(Path.GetFileName).OfType<string>()];
    }

    public async Task<string?> GetPromptFileContentAsync(string fileName, string? folderName = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("fileName required", nameof(fileName));
        try
        {
            var dir = Path.GetFullPath(GetDirectory(folderName));
            var file = Path.GetFullPath(Path.Combine(dir, fileName));
            if (!file.StartsWith(dir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Invalid filename path.");
            if (!File.Exists(file)) throw new FileNotFoundException("O ficheiro de prompt não existe.");
            return await File.ReadAllTextAsync(file, cancellationToken);
        }
        catch (Exception ex) { _logger.LogError(ex, "Erro ao ler prompt: {File}", fileName); throw; }
    }

    public async Task SavePromptFileAsync(string fileName, string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("fileName required", nameof(fileName));
        if (content is null) throw new ArgumentNullException(nameof(content));
        try
        {
            var dir = Path.GetFullPath(GetDirectory(null));
            Directory.CreateDirectory(dir);
            var file = Path.GetFullPath(Path.Combine(dir, fileName));
            if (!file.StartsWith(dir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Invalid filename.");
            await File.WriteAllTextAsync(file, content, cancellationToken);
            _logger.LogInformation("Saved prompt file: {File}", file);
        }
        catch (Exception ex) { _logger.LogError(ex, "Erro ao gravar prompt"); throw; }
    }
}
