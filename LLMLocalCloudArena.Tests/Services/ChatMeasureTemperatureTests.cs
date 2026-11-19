using LLMLocalCloudArena.Services;

namespace LLMLocalCloudArena.Tests.Services;

public class ChatMeasureTemperatureTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ObterTemperaturaRecomendada_PromptVazio_RetornaNeutroFactual(string? prompt)
    {
        Assert.Equal(0.20, ChatMeasureTemperature.ObterTemperaturaRecomendada(prompt));
    }

    [Fact]
    public void ObterTemperaturaRecomendada_PromptFortementeFactual_DetalheTecnico_RetornaBaixa()
    {
        // Prompt factual/técnico deve levar a temperatura baixa (rigor)
        double temp = ChatMeasureTemperature.ObterTemperaturaRecomendada("como funciona o pull request do git passo a passo");
        Assert.True(temp <= 0.30, $"Esperava temperatura baixa, obtive {temp}");
    }

    [Fact]
    public void ObterTemperaturaRecomendada_PromptFortementeCriativo_RetornaAlta()
    {
        // Prompt criativo deve levar a temperatura alta
        double temp = ChatMeasureTemperature.ObterTemperaturaRecomendada("escreve um poema inventivo sobre o mar e a liberdade");
        Assert.True(temp >= 0.65, $"Esperava temperatura alta, obtive {temp}");
    }

    [Fact]
    public void ObterTemperaturaRecomendada_PromptNeutro_RetornaValorIntermedio()
    {
        double temp = ChatMeasureTemperature.ObterTemperaturaRecomendada("o que achas da ideia");
        // Não deve ser nem o extremo mais baixo nem o mais alto
        Assert.InRange(temp, 0.10, 0.90);
    }

    [Theory]
    [InlineData("café", "cafe")]
    [InlineData("ação", "acao")]
    [InlineData("pão", "pao")]
    [InlineData("não", "nao")]
    [InlineData("coração", "coracao")]
    public void RemoverAcentos_RemoveDiacriticos(string texto, string esperado)
    {
        Assert.Equal(esperado, ChatMeasureTemperature.RemoverAcentos(texto));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RemoverAcentos_EntradaVaziaOuNull_RetornaVazio(string? texto)
    {
        Assert.Equal("", ChatMeasureTemperature.RemoverAcentos(texto));
    }
}
