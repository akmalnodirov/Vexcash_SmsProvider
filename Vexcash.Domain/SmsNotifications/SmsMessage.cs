using Vexcash.Domain.Common;

namespace Vexcash.Domain.SmsNotifications;

public sealed class SmsMessage : BaseEntity
{
    public SmsProcessingStatus ProcessingStatus { get; private set; }
        = SmsProcessingStatus.Pending;

    public SmsDeliveryStatus DeliveryStatus { get; private set; }
        = SmsDeliveryStatus.NotAvailable;

    public Guid CustomerId { get; private set; }
    public Guid CreditId { get; private set; }
    public Guid TemplateId { get; private set; }
    public string RecipientPhoneNumber { get; private set; }
    public string Sender { get; private set; }
    public string Body { get; private set; }
    public string CustomerName { get; private set; }
    public string CreditNumber { get; private set; }
    public decimal CreditAmount { get; private set; }
    public string CreditCurrency { get; private set; }
    public DateOnly CreditDueDate { get; private set; }
    public string TemplateName { get; private set; }
    public string ClientId { get; private set; }
    public string IdempotencyKey { get; private set; }
    public string RequestHash { get; private set; }
    public string Provider { get; private set; }
    public string ProviderReference { get; private set; }
    public string ProviderIdempotencyKey { get; private set; }
    public string? ProviderMessageId { get; private set; }
    public string? ProviderStatus { get; private set; }
    public DateTime? ProviderStatusAt { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime? NextAttemptAt { get; private set; }
    public string? LastErrorCode { get; private set; }
    public string? LastErrorMessage { get; private set; }

    public string? ProviderRequest { get; private set; }

    private SmsMessage(
        Guid customerId,
        Guid creditId,
        Guid templateId,
        string recipientPhoneNumber,
        string sender,
        string body,
        string customerName,
        string creditNumber,
        decimal creditAmount,
        string creditCurrency,
        DateOnly creditDueDate,
        string templateName,
        string clientId,
        string idempotencyKey,
        string requestHash,
        string provider

        )
    {
        RecipientPhoneNumber = recipientPhoneNumber;
        Sender = sender;
        Body = body;
        CustomerName = customerName;
        CreditNumber = creditNumber;
        CreditAmount = creditAmount;
        CreditCurrency = creditCurrency;
        CreditDueDate = creditDueDate;
        TemplateName = templateName;
        CustomerId = customerId;
        CreditId = creditId;
        TemplateId = templateId;
        ClientId = clientId;
        IdempotencyKey = idempotencyKey;
        RequestHash = requestHash;
        Provider = provider;
        ProviderReference = Id.ToString("N");
        ProviderIdempotencyKey = ProviderReference;
    }

    public void PrepareProviderRequest(string serializedBody)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serializedBody);

        if (ProviderRequest is null)
            ProviderRequest = serializedBody;
    }

    public bool TryStartProcessing(DateTime nowUtc)
    {
        if (nowUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Processing time must be UTC.", nameof(nowUtc));

        bool isReady =
            ProcessingStatus == SmsProcessingStatus.Pending ||
            (ProcessingStatus == SmsProcessingStatus.RetryPending && NextAttemptAt.HasValue && NextAttemptAt.Value <= nowUtc);

        if (!isReady)
            return false;

        ProcessingStatus = SmsProcessingStatus.Processing;
        AttemptCount++;
        NextAttemptAt = null;

        return true;
    }

    // When we get an error from the provider, we can schedule a retry for a later time.
    public bool TryScheduleRetry(DateTime retryAtUtc, string errorCode, string errorMessage)
    {
        if (ProcessingStatus != SmsProcessingStatus.Processing)
            return false;

        if (retryAtUtc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Retry time must be UTC.", nameof(retryAtUtc));

        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);

        ProcessingStatus = SmsProcessingStatus.RetryPending;
        NextAttemptAt = retryAtUtc;
        LastErrorCode = errorCode;
        LastErrorMessage = errorMessage;

        return true;
    }

    // When we get an error from the provider, but we don't know if the message was sent or not, we can mark it as unknown outcome.
    public bool TryMarkUnknownOutcome(string errorCode, string errorMessage)
    {
        if (ProcessingStatus != SmsProcessingStatus.Processing)
            return false;

        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);

        ProcessingStatus = SmsProcessingStatus.UnknownOutcome;
        NextAttemptAt = null;
        LastErrorCode = errorCode;
        LastErrorMessage = errorMessage;

        return true;
    }

    // We call this method when we get a successful response from the provider, and we have a provider message ID.
    public bool TryMarkSubmitted(string providerMessageId)
    {
        if (ProcessingStatus != SmsProcessingStatus.Processing && ProcessingStatus != SmsProcessingStatus.UnknownOutcome)
            return false;

        ArgumentException.ThrowIfNullOrWhiteSpace(providerMessageId);

        ProviderMessageId = providerMessageId;
        ProcessingStatus = SmsProcessingStatus.Submitted;
        NextAttemptAt = null;
        LastErrorCode = null;
        LastErrorMessage = null;

        if (DeliveryStatus == SmsDeliveryStatus.NotAvailable)
            DeliveryStatus = SmsDeliveryStatus.AwaitingDelivery;

        return true;
    }

    // When the provider explicitly rejects the submission and
    // either the rejection is permanent (for example, an invalid recipient number)
    // or this was the last allowed attempt.
    public bool TryMarkFailed(string errorCode, string errorMessage)
    {
        if (ProcessingStatus != SmsProcessingStatus.Processing)
            return false;

        ArgumentException.ThrowIfNullOrWhiteSpace(errorCode);

        ProcessingStatus = SmsProcessingStatus.Failed;
        NextAttemptAt = null;
        LastErrorCode = errorCode;
        LastErrorMessage = errorMessage;

        return true;
    }

    public bool TryUpdateDeliveryStatus(
        SmsDeliveryStatus deliveryStatus,
        string providerStatus,
        DateTime eventOccuredAt)
    {
        if (ProcessingStatus != SmsProcessingStatus.Submitted)
            return false;

        ArgumentException.ThrowIfNullOrWhiteSpace(providerStatus);

        if (eventOccuredAt.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Provider status time must be UTC.", nameof(eventOccuredAt));

        if (deliveryStatus == SmsDeliveryStatus.NotAvailable)
            return false;

        if (ProviderStatusAt.HasValue && eventOccuredAt <= ProviderStatusAt.Value)
            return false;

        DeliveryStatus = deliveryStatus;
        ProviderStatus = providerStatus;
        ProviderStatusAt = eventOccuredAt;

        return true;
    }

    public static SmsMessage Create(
        Guid customerId,
        Guid creditId,
        Guid templateId,
        string recipientPhoneNumber,
        string sender,
        string body,
        string customerName,
        string creditNumber,
        decimal creditAmount,
        string creditCurrency,
        DateOnly creditDueDate,
        string templateName,
        string clientId,
        string idempotencyKey,
        string requestHash,
        string provider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(body);
        ArgumentException.ThrowIfNullOrWhiteSpace(sender);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        return new SmsMessage(
            customerId, creditId, templateId,
            recipientPhoneNumber, sender, body,
            customerName, creditNumber, creditAmount, creditCurrency, creditDueDate,
            templateName, clientId, idempotencyKey, requestHash, provider);
    }
}
