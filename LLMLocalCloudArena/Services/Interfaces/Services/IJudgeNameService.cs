using LLMLocalCloudArena.Services.Interfaces.Repositories;

namespace LLMLocalCloudArena.Services.Interfaces.Services;

public interface IJudgeNameService
{
    const string DefaultName1 = "ChatGPT";
    const string DefaultName2 = "Grok";

    Task<string> GetName1Async();
    Task<string> GetName2Async();
}
