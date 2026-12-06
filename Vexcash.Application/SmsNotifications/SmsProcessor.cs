using Vexcash.Application.Common;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Application.SmsNotifications;

public sealed class SmsProcessor(ISmsMessageRepository smsMessages, IUnitOfWork unitOfWork, ISmsProvider smsProvider, ISmsOutbox smsOutbox)
{
    private async Task<bool> TryStartAttemptAsync(SmsMessage message, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        if (!message.TryStartProcessing(nowUtc))
            return false;

        if (message.ProviderRequest is null)
        {
            var requestBody = smsProvider.BuildRequest(message);
            message.PrepareProviderRequest(requestBody);
        }

        var history = new SmsMessageHistory(
            smsMessageId: message.Id,
            eventType: SmsHistoryEventType.AttemptStarted,
            eventTime: nowUtc,
            source: "Consumer");

        smsMessages.AddHistory(history);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task SaveSubmittedAsync(SmsMessage message, string providerMessageId, CancellationToken cancellationToken)
    {
        if (!message.TryMarkSubmitted(providerMessageId))
            throw new InvalidOperationException($"Cannot mark SMS {message.Id} as submitted from {message.ProcessingStatus}.");

        var history = new SmsMessageHistory(
            smsMessageId: message.Id,
            eventType: SmsHistoryEventType.SubmissionConfirmed,
            eventTime: DateTime.UtcNow,
            source: "Consumer",
            attemptNumber: message.AttemptCount,
            providerMessageId: providerMessageId);

        smsMessages.AddHistory(history);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveUnknownOutcomeAsync(SmsMessage message, SmsSubmissionResult.UnknownOutcome outcome, CancellationToken cancellationToken)
    {
        if (!message.TryMarkUnknownOutcome(outcome.ErrorCode, outcome.ErrorMessage))
            throw new InvalidOperationException($"Cannot mark SMS {message.Id} as unknown from {message.ProcessingStatus}.");

        var history = new SmsMessageHistory(
            smsMessageId: message.Id,
            eventType: SmsHistoryEventType.OutcomeUnknown,
            eventTime: DateTime.UtcNow,
            source: "Consumer",
            attemptNumber: message.AttemptCount,
            detail: outcome.ErrorMessage);

        smsMessages.AddHistory(history);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveFailedAsync(SmsMessage message, string errorCode, string errorMessage, CancellationToken cancellationToken)
    {
        if (!message.TryMarkFailed(errorCode, errorMessage))
            throw new InvalidOperationException($"Cannot mark SMS {message.Id} as failed from {message.ProcessingStatus}.");

        var history = new SmsMessageHistory(
            smsMessageId: message.Id,
            eventType: SmsHistoryEventType.SubmissionFailed,
            eventTime: DateTime.UtcNow,
            source: "Consumer",
            attemptNumber: message.AttemptCount,
            detail: errorMessage);

        smsMessages.AddHistory(history);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task SaveRetryAsync(SmsMessage message, SmsSubmissionResult.RetryableFailure failure, DateTime retryAtUtc, CancellationToken cancellationToken)
    {
        if (!message.TryScheduleRetry(retryAtUtc, failure.ErrorCode, failure.ErrorMessage))
            throw new InvalidOperationException($"Cannot schedule a retry for SMS {message.Id} from {message.ProcessingStatus}.");

        var history = new SmsMessageHistory(
            smsMessageId: message.Id,
            eventType: SmsHistoryEventType.RetryScheduled,
            eventTime: DateTime.UtcNow,
            source: "Consumer",
            attemptNumber: message.AttemptCount,
            detail: failure.ErrorMessage);

        smsMessages.AddHistory(history);
        smsOutbox.AddProcessingRequest(message.Id, retryAtUtc);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task HandleRetryAsync(SmsMessage message, SmsSubmissionResult.RetryableFailure failure, CancellationToken cancellationToken)
    {
        const int maxAttempts = 7;

        if (message.AttemptCount >= maxAttempts)
        {
            await SaveFailedAsync(message, failure.ErrorCode, failure.ErrorMessage, cancellationToken);
            return;
        }

        var delaySeconds = 5 * Math.Pow(2, message.AttemptCount - 1);
        var jitterSeconds = Random.Shared.NextDouble();
        var retryAtUtc = DateTime.UtcNow.AddSeconds(Math.Min(delaySeconds + jitterSeconds, 300));

        if (failure.RetryAfterUtc is DateTime providerRetryAt && providerRetryAt > retryAtUtc)
            retryAtUtc = providerRetryAt;

        await SaveRetryAsync(message, failure, retryAtUtc, cancellationToken);
    }

    public async Task<SmsProcessingStatus?> ProcessAsync(Guid smsMessageId, CancellationToken cancellationToken)
    {
        var message = await smsMessages.FindForProcessingAsync(smsMessageId, cancellationToken);

        if (message is null)
            return null;

        if (!await TryStartAttemptAsync(message, cancellationToken))
            return message.ProcessingStatus;

        var requestBody = message.ProviderRequest ?? throw new InvalidOperationException($"SMS {message.Id} has no saved provider request.");

        var result = await smsProvider.SendAsync(requestBody, message.ProviderIdempotencyKey, cancellationToken);

        switch (result)
        {
            case SmsSubmissionResult.Submitted submitted:
                await SaveSubmittedAsync(message, submitted.ProviderMessageId, cancellationToken);
                break;

            case SmsSubmissionResult.RetryableFailure retryable:
                await HandleRetryAsync(message, retryable, cancellationToken);
                break;

            case SmsSubmissionResult.PermanentFailure failure:
                await SaveFailedAsync(message, failure.ErrorCode, failure.ErrorMessage, cancellationToken);
                break;

            case SmsSubmissionResult.UnknownOutcome unknown:
                await SaveUnknownOutcomeAsync(message, unknown, cancellationToken);
                break;

            default:
                throw new InvalidOperationException($"Unexpected SMS submission result: {result.GetType().Name}.");
        }

        return message.ProcessingStatus;
    }

    public async Task RecoverAsync(Guid smsMessageId, CancellationToken cancellationToken)
    {
        var message = await smsMessages.FindForProcessingAsync(smsMessageId, cancellationToken);

        if (message is null)
            return;

        if (message.ProcessingStatus != SmsProcessingStatus.Processing && message.ProcessingStatus != SmsProcessingStatus.UnknownOutcome)
            return;

        var providerMessageId = await smsProvider.FindMessageIdAsync(message.ProviderReference, cancellationToken);

        if (providerMessageId is not null)
        {
            await SaveSubmittedAsync(message, providerMessageId, cancellationToken);
            return;
        }

        if (message.ProcessingStatus == SmsProcessingStatus.Processing)
        {
            var outcome = new SmsSubmissionResult.UnknownOutcome("Bird.SubmissionUnconfirmed", "Bird's message lookup could not confirm a unique submission.");

            await SaveUnknownOutcomeAsync(message, outcome, cancellationToken);
        }
    }
}