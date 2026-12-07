using Vexcash.Application.Common;
using Vexcash.Application.CreditManagement;
using Vexcash.Domain.Common;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Application.SmsNotifications;

public class SmsService(
    ISmsMessageRepository smsMessages,
    ICreditLookup creditLookup,
    ISmsTemplateRepository smsTemplates,
    ISmsOutbox smsOutbox,
    IUnitOfWork unitOfWork,
    ISmsProvider smsProvider,
    IOutboxSignal outboxSignal)
{
    public async Task<Result<Guid>> AcceptAsync(AcceptSmsRequest request, string sender, CancellationToken cancellationToken)
    {
        var requestHash = request.ComputeRequestHash();

        var existing = await smsMessages.FindByIdempotencyKeyAsync(
            request.ClientId,
            request.IdempotencyKey,
            cancellationToken);

        if (existing is not null)
        {
            if (existing.RequestHash == requestHash)
                return Result<Guid>.Success(existing.Id);

            return Result<Guid>.Failure(ErrorCodes.Sms.IdempotencyConflict);
        }

        var credit = await creditLookup.FindDetailsAsync(request.CreditId, cancellationToken);
        if (credit is null)
            return Result<Guid>.Failure("Credit.NotFound");

        var template = await smsTemplates.FindByIdAsync(request.TemplateId, cancellationToken);

        if (template is null)
            return Result<Guid>.Failure("Template.NotFound");

        if (!template.IsActive)
            return Result<Guid>.Failure("Template.Inactive");

        var body = SmsTemplateRenderer.Render(
            template,
            credit.CustomerName,
            credit.CreditNumber,
            credit.Amount,
            credit.Currency,
            credit.DueDate);

        var message = SmsMessage.Create(
            customerId: credit.CustomerId,
            creditId: credit.CreditId,
            templateId: template.Id,
            recipientPhoneNumber: credit.PhoneNumber,
            sender: sender,
            body: body,
            customerName: credit.CustomerName,
            creditNumber: credit.CreditNumber,
            creditAmount: credit.Amount,
            creditCurrency: credit.Currency,
            creditDueDate: credit.DueDate,
            templateName: template.Name,
            clientId: request.ClientId,
            idempotencyKey: request.IdempotencyKey,
            requestHash: request.ComputeRequestHash(),
            provider: smsProvider.Name);


        smsMessages.Add(message);

        var history = new SmsMessageHistory(
            smsMessageId: message.Id,
            eventType: SmsHistoryEventType.MessageCreated,
            eventTime: DateTime.UtcNow,
            source: "Api");

        smsMessages.AddHistory(history);

        smsOutbox.AddProcessingRequest(message.Id);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            outboxSignal.Notify();

            return Result<Guid>.Success(message.Id);
        }
        catch (SmsIdempotencyKeyAlreadyExistsException)
        {
            var savedMessage = await smsMessages.FindByIdempotencyKeyAsync(
                request.ClientId,
                request.IdempotencyKey,
                cancellationToken);

            if (savedMessage is null)
                throw;

            if (savedMessage.RequestHash == requestHash)
                return Result<Guid>.Success(savedMessage.Id);

            return Result<Guid>.Failure(ErrorCodes.Sms.IdempotencyConflict);
        }
    }

    public async Task<Result<SmsMessage>> GetByIdAsync(Guid smsMessageId, string clientId, CancellationToken cancellationToken)
    {
        var message = await smsMessages.FindByIdAsync(smsMessageId, clientId, cancellationToken);

        if (message is null)
            return Result<SmsMessage>.Failure(ErrorCodes.Sms.SmsNotFound);

        return Result<SmsMessage>.Success(message);
    }

    public async Task<Result<SmsMessage>> ApplyWebhookUpdate(
        string provider,
        string providerMessageId,
        string providerStatus,
        SmsDeliveryStatus status,
        DateTime eventTime,
        CancellationToken ctToken)
    {
        var message = await smsMessages.FindByProviderMessageIdAsync(provider, providerMessageId, ctToken);

        if (message is null)
            return Result<SmsMessage>.Failure(ErrorCodes.Sms.SmsNotFound);

        var updateResult = message.TryUpdateDeliveryStatus(status, providerStatus, eventTime);
        if (updateResult)
        {
            var history = new SmsMessageHistory(
                smsMessageId: message.Id,
                eventType: SmsHistoryEventType.MessageCreated,
                eventTime: DateTime.UtcNow,
                source: "Api");

            smsMessages.AddHistory(history);
        }

        await unitOfWork.SaveChangesAsync(ctToken);

        return Result<SmsMessage>.Success(message);
    }
}
