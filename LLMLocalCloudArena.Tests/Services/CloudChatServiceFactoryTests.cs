using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;
using System.Text;

namespace LLMLocalCloudArena.Tests.Services;

public class CloudChatServiceFactoryTests
{
    private sealed class NoBufferHttpContent : HttpContent
    {
        private readonly string _body;

        public NoBufferHttpContent(string body) => _body = body;

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            => throw new InvalidOperationException("O corpo não deve ser bufferizado antes do streaming.");

        protected override bool TryComputeLength(out long length)
        {
            length = -1;
            return false;
        }

        protected override Task<Stream> CreateContentReadStreamAsync(CancellationToken cancellationToken)
            => Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(_body)));
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_responder(request));
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;

        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    private static CloudChatServiceFactory CriarFactory(string sseBody)
    {
        var handler = new StubHandler(request =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new NoBufferHttpContent(sseBody)
            };
            return response;
        });

        var settings = new Mock<ISettingsRepository>();
        settings.Setup(s => s.GetValueAsync(It.IsAny<string>())).ReturnsAsync("chave-teste");

        return new CloudChatServiceFactory(
            new StubHttpClientFactory(handler),
            settings.Object,
            new Mock<ILogger<CloudChatServiceFactory>>().Object);
    }

    private static async Task<string> ConsumirAsync(CloudChatServiceFactory factory, CloudChatPayload payload)
    {
        var sb = new StringBuilder();
        await foreach (var chunk in factory.StreamChatAsync(payload))
        {
            sb.Append(chunk.Text);
        }
        return sb.ToString();
    }

    [Fact]
    public async Task StreamChatAsync_OpenRouter_LeStreamSemBufferizarOTexto()
    {
        const string sse =
            "data: {\"choices\":[{\"delta\":{\"content\":\"Olá\"}}]}\n\n" +
            "data: {\"choices\":[{\"delta\":{\"content\":\" mundo\"}}]}\n\n" +
            "data: [DONE]\n\n";
        var factory = CriarFactory(sse);
        var payload = new CloudChatPayload
        {
            Provider = "OpenRouter",
            Model = "openrouter/free",
            Messages = [new CloudChatMessage { Role = "user", Content = "olá" }]
        };

        string texto = await ConsumirAsync(factory, payload);

        Assert.Equal("Olá mundo", texto);
    }

    [Fact]
    public async Task StreamChatAsync_Gemini_LeStreamSemBufferizarOTexto()
    {
        const string sse =
            "data: {\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Olá\"}]}}]}\n\n" +
            "data: {\"candidates\":[{\"content\":{\"parts\":[{\"text\":\" Gemini\"}]}}]}\n\n";
        var factory = CriarFactory(sse);
        var payload = new CloudChatPayload
        {
            Provider = "Gemini",
            Model = "gemini-flash-latest",
            Messages = [new CloudChatMessage { Role = "user", Content = "olá" }]
        };

        string texto = await ConsumirAsync(factory, payload);

        Assert.Equal("Olá Gemini", texto);
    }
}
