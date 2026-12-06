namespace Vexcash.Api.Responses;

public sealed record SendSmsResponse(Guid SmsMessageId, string StatusUrl);