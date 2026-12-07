using System.Text.Json.Serialization;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Providers.Bird;

public sealed class SmsWebhookRequest
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; }

    [JsonPropertyName("data")]
    public SmsWebhookData? Data { get; init; }

    public SmsDeliveryStatus? GetDeliveryStatus() => Type switch
    {
        "sms.accepted" or "sms.sent" => SmsDeliveryStatus.AwaitingDelivery,
        "sms.delivered" => SmsDeliveryStatus.Delivered,
        "sms.undelivered" or "sms.failed" or "sms.rejected" => SmsDeliveryStatus.DeliveryFailed,
        "sms.expired" => SmsDeliveryStatus.Expired,
        _ => null
    };
}

public sealed class SmsWebhookData
{
    [JsonPropertyName("sms_id")]
    public string? SmsId { get; init; }
}
