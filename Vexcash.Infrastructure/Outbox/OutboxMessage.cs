namespace Vexcash.Infrastructure.Outbox;

public enum OutboxStatus
{
    Pending,
    Published
}

public sealed class OutboxMessage
{
    public Guid Id { get; private set; }
    public Guid SmsMessageId { get; private set; }
    public OutboxStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime? PublishedAt { get; private set; }
    public string? LastError { get; private set; }

    private OutboxMessage()
    {
    }

    public OutboxMessage(Guid smsMessageId, DateTime createdAt, DateTime? publishAt = null)
    {
        if (smsMessageId == Guid.Empty)
            throw new ArgumentException("SMS message ID is required.", nameof(smsMessageId));

        EnsureUtc(createdAt, nameof(createdAt));

        if (publishAt.HasValue)
            EnsureUtc(publishAt.Value, nameof(publishAt));

        Id = Guid.NewGuid();
        SmsMessageId = smsMessageId;
        Status = OutboxStatus.Pending;
        CreatedAt = createdAt;
        NextAttemptAt = publishAt ?? createdAt;
    }

    public void StartPublishAttempt(DateTime nowUtc)
    {
        EnsurePending();
        EnsureUtc(nowUtc, nameof(nowUtc));

        if (nowUtc < NextAttemptAt)
            throw new InvalidOperationException("The publish attempt is not due yet.");

        AttemptCount++;
    }

    public void ScheduleRetry(DateTime nextAttemptAt, string error)
    {
        EnsurePending();
        EnsureUtc(nextAttemptAt, nameof(nextAttemptAt));
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        NextAttemptAt = nextAttemptAt;
        LastError = error;
    }

    public void MarkPublished(DateTime publishedAt)
    {
        EnsurePending();
        EnsureUtc(publishedAt, nameof(publishedAt));

        Status = OutboxStatus.Published;
        PublishedAt = publishedAt;
        LastError = null;
    }

    private void EnsurePending()
    {
        if (Status != OutboxStatus.Pending)
            throw new InvalidOperationException("The outbox message has already been published.");
    }

    private static void EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind != DateTimeKind.Utc)
            throw new ArgumentException("The timestamp must be UTC.", parameterName);
    }
}