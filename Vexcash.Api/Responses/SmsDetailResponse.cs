namespace Vexcash.Api.Responses;

public sealed record SmsDetailsResponse(
    Guid SmsMessageId,
    string ProcessingStatus,
    string DeliveryStatus,
    int AttemptCount,
    Guid CustomerId,
    string CustomerName,
    string RecipientPhoneNumber,
    Guid CreditId,
    string CreditNumber,
    decimal CreditAmount,
    string CreditCurrency,
    DateOnly CreditDueDate,
    Guid TemplateId,
    string TemplateName,
    string Sender,
    string Body,
    string? ProviderMessageId = null);