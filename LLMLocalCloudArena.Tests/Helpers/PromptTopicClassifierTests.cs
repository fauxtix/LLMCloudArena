using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class PromptTopicClassifierTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Classificar_TextoVazioOuNull_RetornaGeral(string? prompt)
    {
        Assert.Equal(PromptTopic.Geral, PromptTopicClassifier.Classificar(prompt));
    }

    [Theory]
    [InlineData("quem foi o rei Dom Dinis (monarquia portuguesa)?", PromptTopic.Historia)]
    [InlineData("quem foi Napoleão Bonaparte?", PromptTopic.Historia)]
    [InlineData("qual é a capital da Finlândia?", PromptTopic.Geografia)]
    [InlineData("que países fazem fronteira com Portugal?", PromptTopic.Geografia)]
    [InlineData("o que é a fotossíntese?", PromptTopic.Ciencia)]
    [InlineData("o que é a gravidade?", PromptTopic.Ciencia)]
    [InlineData("o que é a diabetes tipo 2?", PromptTopic.Saude)]
    [InlineData("quais são os sintomas da gripe?", PromptTopic.Saude)]
    [InlineData("como funciona a internet?", PromptTopic.Tecnologia)]
    [InlineData("como funciona o blockchain?", PromptTopic.Tecnologia)]
    [InlineData("o que é a inflação?", PromptTopic.Economia)]
    [InlineData("o que é a inflação e a deflação?", PromptTopic.Economia)]
    [InlineData("o que diz a lei sobre contratos?", PromptTopic.Direito)]
    [InlineData("o que é um contrato de trabalho?", PromptTopic.Direito)]
    [InlineData("quem pintou a Mona Lisa?", PromptTopic.Arte)]
    [InlineData("quais são as regras do fora de jogo no futebol?", PromptTopic.Desporto)]
    [InlineData("quais são as regras do ténis?", PromptTopic.Desporto)]
    [InlineData("qual é o sinónimo de feliz?", PromptTopic.Lingua)]
    [InlineData("o que é a gramática?", PromptTopic.Lingua)]
    [InlineData("o que é o estoicismo?", PromptTopic.Filosofia)]
    [InlineData("o que é a justiça?", PromptTopic.Filosofia)]
    [InlineData("Fala sobre o sentido da vida, a felicidade e a liberdade, mostrando diferentes formas de pensar e levando as pessoas a refletir sobre a vida e o mundo à sua volta.", PromptTopic.Filosofia)]
    [InlineData("qual é a melhor pizza de Lisboa?", PromptTopic.Geral)]
    public void Classificar_Prompt_RetornaTopicoEsperado(string prompt, PromptTopic esperado)
    {
        Assert.Equal(esperado, PromptTopicClassifier.Classificar(prompt));
    }

    [Fact]
    public void Classificar_HistoriaDaMedicina_PriorizaHistoria()
    {
        // Bate em História e Saúde; a prioridade fixa devolve História.
        Assert.Equal(PromptTopic.Historia, PromptTopicClassifier.Classificar("história da medicina"));
    }
}
