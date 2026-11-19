using LLMLocalCloudArena.Services.Implementations.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Repositories;

namespace LLMLocalCloudArena.Tests.Integration;

public class SettingsRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;
    private readonly ISettingsRepository _repo;

    public SettingsRepositoryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
        _repo = new SettingsRepository(fixture.Context);
    }

    [Fact]
    public async Task SetValor_EDeveleDevolverOMesmo()
    {
        await _repo.SetValueAsync("ApiKeys:Teste", "abc123");
        var valor = await _repo.GetValueAsync("ApiKeys:Teste");
        Assert.Equal("abc123", valor);
    }

    [Fact]
    public async Task SetValor_AtualizaChaveExistente()
    {
        await _repo.SetValueAsync("Chave:Atualizavel", "valor1");
        await _repo.SetValueAsync("Chave:Atualizavel", "valor2");

        var valor = await _repo.GetValueAsync("Chave:Atualizavel");
        Assert.Equal("valor2", valor);
    }

    [Fact]
    public async Task GetValue_ChaveInexistente_DevolveNull()
    {
        var valor = await _repo.GetValueAsync("Chave:Inexistente-xyz");
        Assert.Null(valor);
    }

    [Fact]
    public async Task GetValues_MultiplasChaves_DevolveDiccionario()
    {
        await _repo.SetValueAsync("A:1", "um");
        await _repo.SetValueAsync("A:2", "dois");

        var valores = await _repo.GetValuesAsync(new[] { "A:1", "A:2", "A:3" });
        Assert.Equal("um", valores["A:1"]);
        Assert.Equal("dois", valores["A:2"]);
        Assert.False(valores.ContainsKey("A:3"));
    }

    [Fact]
    public async Task GetValues_ListaVazia_DevolveVazioSemErro()
    {
        var valores = await _repo.GetValuesAsync(new List<string>());
        Assert.Empty(valores);
    }

    [Fact]
    public async Task DeleteValue_EliminaChave()
    {
        await _repo.SetValueAsync("Delete:Chave", "valor");
        await _repo.DeleteValueAsync("Delete:Chave");
        var valor = await _repo.GetValueAsync("Delete:Chave");
        Assert.Null(valor);
    }
}
