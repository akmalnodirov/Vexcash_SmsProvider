namespace Vexcash.Api.Requests;

public sealed record SendSmsRequest(Guid CreditId, Guid TemplateId);
