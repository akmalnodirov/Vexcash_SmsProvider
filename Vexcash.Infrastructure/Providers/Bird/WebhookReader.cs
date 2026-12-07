using Microsoft.Extensions.Options;
using System.Text.Json;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Providers.Bird;

public class WebhookReader(IOptions<BirdOptions> birdOptions)
{
    public BirdWebhookReadResult Read(string webhookId, string timestamp, string signature, byte[] body)
    {
        if (!BirdWebhookSignature.IsValid(
                birdOptions.Value.WebhookSigningSecret, webhookId, timestamp, signature, body))
            return new(BirdWebhookOutcome.InvalidSignature);

        SmsWebhookRequest? webhook;
        try
        {
            webhook = JsonSerializer.Deserialize<SmsWebhookRequest>(body);
        }
        catch (JsonException)
        {
            return new(BirdWebhookOutcome.Malformed);
        }

        if (webhook?.Data?.SmsId is null)
            return new(BirdWebhookOutcome.Malformed);

        var status = webhook.GetDeliveryStatus();
        if (status is null)
            return new(BirdWebhookOutcome.Ignored);

        return new(
            BirdWebhookOutcome.DeliveryUpdate,
            new BirdDeliveryUpdate(webhook.Data.SmsId, status.Value, webhook.Type, webhook.Timestamp.UtcDateTime));
    }
}

public enum BirdWebhookOutcome
{
    InvalidSignature,
    Malformed,
    Ignored,
    DeliveryUpdate
}

public sealed record BirdDeliveryUpdate(
    string ProviderMessageId,
    SmsDeliveryStatus Status,
    string ProviderStatus,
    DateTime OccurredAt);

public sealed record BirdWebhookReadResult(BirdWebhookOutcome Outcome, BirdDeliveryUpdate? Update = null);
