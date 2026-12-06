using System.Text.Json.Serialization;
using Vexcash.Domain.SmsNotifications;

public sealed record BirdSmsWebhookRequest(

    [property: JsonPropertyName("type")]
    string Type,

    [property: JsonPropertyName("timestamp")]
    DateTimeOffset Timestamp,

    [property: JsonPropertyName("data")] BirdSmsWebhookData Data)
{
    public SmsDeliveryStatus? GetDeliveryStatus()
    {
        return Type switch
        {
            "sms.accepted" or "sms.sent" => SmsDeliveryStatus.AwaitingDelivery,
            "sms.delivered" => SmsDeliveryStatus.Delivered,
            "sms.undelivered" or "sms.failed" or "sms.rejected" => SmsDeliveryStatus.DeliveryFailed,
            "sms.expired" => SmsDeliveryStatus.Expired,
            _ => null
        };
    }
}

public sealed record BirdSmsWebhookData(

    [property: JsonPropertyName("sms_id")]
    string SmsId
);