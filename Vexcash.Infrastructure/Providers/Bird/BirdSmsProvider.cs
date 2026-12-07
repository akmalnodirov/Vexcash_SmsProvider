using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Vexcash.Application.SmsNotifications;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Providers.Bird;

public sealed class BirdSmsProvider : ISmsProvider
{
    public string Name => "Bird";

    private readonly HttpClient _httpClient;

    public string BuildRequest(SmsMessage message)
    {
        return JsonSerializer.Serialize(new
        {
            from = message.Sender,
            to = message.RecipientPhoneNumber,
            text = message.Body,
            category = "transactional",
            reference = message.ProviderReference
        });
    }

    public BirdSmsProvider(HttpClient httpClient, IOptions<BirdOptions> options)
    {
        _httpClient = httpClient;

        var settings = options.Value;
        httpClient.BaseAddress = new Uri(settings.BaseUrl);

        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        }
    }

    private static HttpRequestMessage CreateSendRequest(string requestBody, string providerIdempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "v1/sms/messages")
        {
            Content = new StringContent(requestBody, System.Text.Encoding.UTF8, "application/json")
        };

        request.Headers.Add("Idempotency-Key", providerIdempotencyKey);

        return request;
    }

    private static string? ReadMessageId(string responseBody)
    {
        try
        {
            var response = JsonNode.Parse(responseBody) as JsonObject;
            var id = response?["id"] as JsonValue;

            if (id is not null && id.TryGetValue<string>(out var messageId))
                return messageId;
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static SmsSubmissionResult ReadAcceptedResponse(string responseBody)
    {
        var messageId = ReadMessageId(responseBody);

        if (string.IsNullOrWhiteSpace(messageId))
            return new SmsSubmissionResult.UnknownOutcome("Bird.InvalidResponse", "Bird returned an acceptance response without a readable message ID.");

        return new SmsSubmissionResult.Submitted(messageId);
    }

    private static SmsSubmissionResult GetFailureResult(HttpStatusCode statusCode, string errorCode, string errorMessage)
    {
        if (statusCode == HttpStatusCode.TooManyRequests || (statusCode == HttpStatusCode.ServiceUnavailable && errorCode == "E01033"))
            return new SmsSubmissionResult.RetryableFailure(errorCode, errorMessage);

        if (statusCode == HttpStatusCode.Conflict && errorCode == "E01005")
            return new SmsSubmissionResult.PermanentFailure(errorCode, errorMessage);

        if (statusCode == HttpStatusCode.RequestTimeout || statusCode == HttpStatusCode.Conflict || (int)statusCode >= 500)
            return new SmsSubmissionResult.UnknownOutcome(errorCode, errorMessage);

        return new SmsSubmissionResult.PermanentFailure(errorCode, errorMessage);
    }

    private static SmsSubmissionResult ReadFailureResponse(HttpStatusCode statusCode, string responseBody)
    {
        var errorCode = $"Bird.Http{(int)statusCode}";
        var errorMessage = $"Bird returned HTTP {(int)statusCode}.";

        try
        {
            var response = JsonNode.Parse(responseBody) as JsonObject;

            if (response?["error"] is JsonObject error)
            {
                errorCode = error["code"]?.ToString() ?? errorCode;
                errorMessage = error["message"]?.ToString() ?? errorMessage;
            }
        }
        catch (JsonException)
        {
        }

        return GetFailureResult(statusCode, errorCode, errorMessage);
    }

    public async Task<SmsSubmissionResult> SendAsync(string requestBody, string providerIdempotencyKey, CancellationToken cancellationToken)
    {
        using var request = CreateSendRequest(requestBody, providerIdempotencyKey);

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.StatusCode == HttpStatusCode.Accepted)
                return ReadAcceptedResponse(responseBody);

            if ((int)response.StatusCode >= 400)
                return ReadFailureResponse(response.StatusCode, responseBody);

            return new SmsSubmissionResult.UnknownOutcome("Bird.UnexpectedStatus", $"Bird returned an unexpected HTTP status {(int)response.StatusCode}.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new SmsSubmissionResult.UnknownOutcome("Bird.Timeout", "The request timed out before Bird's response could be confirmed.");
        }
        catch (HttpRequestException ex)
        {
            return new SmsSubmissionResult.UnknownOutcome("Bird.NetworkError", ex.Message);
        }
    }

    public async Task<string?> FindMessageIdAsync(string providerReference, CancellationToken cancellationToken)
    {
        var reference = Uri.EscapeDataString(providerReference);
        var path = $"v1/sms/messages?reference={reference}&direction=outbound&limit=2";

        using var response = await _httpClient.GetAsync(path, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonNode.Parse(body) as JsonObject;

        if (result?["data"] is not JsonArray messages)
            throw new JsonException("Bird's lookup response is missing the message list.");

        if (messages.Count != 1 || result["next_cursor"] is not null)
            return null;

        var id = messages[0]?["id"]?.GetValue<string>();

        if (string.IsNullOrWhiteSpace(id))
            throw new JsonException("Bird's lookup response is missing the message ID.");

        return id;
    }
}
