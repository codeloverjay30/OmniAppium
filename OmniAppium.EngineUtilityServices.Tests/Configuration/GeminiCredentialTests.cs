using FluentAssertions;
using OmniAppiumDemo.Configuration;

namespace OmniAppium.EngineUtilityServices.Tests.Configuration;

public sealed class GeminiCredentialTests
{
    private sealed class Probe : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            request.RequestUri!.Query.Should().BeEmpty();
            request.Headers.GetValues("x-goog-api-key").Should().Equal("test-only");
            return Task.FromResult(new HttpResponseMessage());
        }
    }

    [Fact]
    public async Task GoogleReceivesHeaderWithoutQuery()
    {
        var probe = new Probe();
        using var client = new HttpClient(new GeminiCredential.KeyHandler("test-only", probe));
        using var response = await client.PostAsync("https://generativelanguage.googleapis.com/v1/models/test:generateContent?key=",
            null, TestContext.Current.CancellationToken);
        probe.Calls.Should().Be(1);
    }

    [Theory]
    [InlineData("http://generativelanguage.googleapis.com/")]
    [InlineData("https://generativelanguage.googleapis.com.example.org/")]
    [InlineData("https://generativelanguage.googleapis.com:8443/")]
    [InlineData("https://generativelanguage.googleapis.com/?key=test-only")]
    public async Task InvalidDestinationNeverReachesTransport(string url)
    {
        var probe = new Probe();
        using var client = new HttpClient(new GeminiCredential.KeyHandler("test-only", probe));
        Func<Task> send = () => client.PostAsync(url, null, TestContext.Current.CancellationToken);
        await send.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Unexpected Gemini API endpoint or query.");
        probe.Calls.Should().Be(0);
    }
}
