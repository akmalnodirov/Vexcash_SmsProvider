using Vexcash.Domain.Common;

namespace Vexcash.Domain.SmsNotifications;

public sealed class SmsMessageHistory : BaseEntity
{
    public Guid SmsMessageId { get; private set; }
    public SmsHistoryEventType EventType { get; private set; }
    public DateTime EventTime { get; private set; }
    public string Source { get; private set; }
    public int? AttemptNumber { get; private set; }
    public string? Detail { get; private set; }
    public string? ProviderMessageId { get; private set; }

    public SmsMessageHistory(
        Guid smsMessageId,
        SmsHistoryEventType eventType,
        DateTime eventTime,
        string source,
        int? attemptNumber = null,
        string? detail = null,
        string? providerMessageId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        if (eventTime.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Event time must be UTC.", nameof(eventTime));

        if (attemptNumber is <= 0)
            throw new ArgumentOutOfRangeException(nameof(attemptNumber));

        SmsMessageId = smsMessageId;
        EventType = eventType;
        EventTime = eventTime;
        Source = source;
        AttemptNumber = attemptNumber;
        Detail = detail;
        ProviderMessageId = providerMessageId;
    }
}
