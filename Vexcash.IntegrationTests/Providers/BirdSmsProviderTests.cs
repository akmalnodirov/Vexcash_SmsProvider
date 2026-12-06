using Microsoft.Extensions.Options;
using System.Net;
using System.Text;
using Vexcash.Application.SmsNotifications;
using Vexcash.Infrastructure.Providers;
using Xunit;

namespace Vexcash.IntegrationTests.Providers;

public sealed class BirdSmsProviderTests
{
    [Fact]
    public async Task SendAsyncReturnsSubmittedWhenBirdAcceptsMessage()
    {
        const string savedRequestBody = """{ "to": "+491234567890", "text": "Payment reminder" }""";
        const string savedIdempotencyKey = "sms-test-key-001";

        var handler = new CapturingHttpMessageHandler();
        using var httpClient = new HttpClient(handler);

        var options = Options.Create(new BirdOptions
        {
            BaseUrl = "https://bird.test/",
            ApiKey = string.Empty
        });

        var provider = new BirdSmsProvider(httpClient, options);

        var result = await provider.SendAsync(savedRequestBody, savedIdempotencyKey, CancellationToken.None);

        Assert.Equal(savedRequestBody, handler.RequestBody);
        Assert.Equal(savedIdempotencyKey, handler.IdempotencyKey);

        var submitted = Assert.IsType<SmsSubmissionResult.Submitted>(result);
        Assert.Equivalent(new SmsSubmissionResult.Submitted("sms-123"), submitted);
    }

    private sealed class CapturingHttpMessageHandler : HttpMessageHandler
    {
        public string ResponseBody { get; init; } = """{"id":"sms-123"}""";
        public string? RequestBody { get; private set; }
        public string? IdempotencyKey { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            IdempotencyKey = request.Headers.GetValues("Idempotency-Key").Single();

            return new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new StringContent(ResponseBody, Encoding.UTF8, "application/json")
            };
        }
    }

    [Fact]
    public async Task SendAsyncReturnsUnknownOutcomeWhenAcceptedResponseHasNoId()
    {
        var handler = new CapturingHttpMessageHandler { ResponseBody = "{}" };
        using var httpClient = new HttpClient(handler);

        var options = Options.Create(new BirdOptions
        {
            BaseUrl = "https://bird.test/",
            ApiKey = string.Empty
        });

        var provider = new BirdSmsProvider(httpClient, options);

        var result = await provider.SendAsync("""{ "text": "Payment reminder" }""", "sms-test-key-002", CancellationToken.None);

        Assert.IsType<SmsSubmissionResult.UnknownOutcome>(result);
    }
}