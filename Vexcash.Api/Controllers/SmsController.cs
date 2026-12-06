using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Vexcash.Api.Extensions;
using Vexcash.Api.Filters;
using Vexcash.Api.Requests;
using Vexcash.Api.Responses;
using Vexcash.Application.SmsNotifications;

namespace Vexcash.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/sms")]
public sealed class SmsController(
    SmsService smsService,
    IConfiguration configuration) : ControllerBase
{
    //TODO IN every method we need to add what it produces later
    [HttpPost]
    [TypeFilter(typeof(ValidateSendSmsRequestFilter))]
    public async Task<ActionResult<SendSmsResponse>> Send([FromBody] SendSmsRequest request, CancellationToken cancellationToken)
    {
        var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(clientId))
            return Unauthorized();

        var idempotencyKey = Request.Headers["Idempotency-Key"][0]!;

        var sender = configuration["Sms:Sender"];

        if (string.IsNullOrWhiteSpace(sender))
            throw new InvalidOperationException("Sms:Sender is missing.");

        var command = new AcceptSmsRequest(request.CreditId, request.TemplateId, clientId, idempotencyKey);

        var result = await smsService.AcceptAsync(command, sender, cancellationToken);

        if (!result.IsSuccess)
            return this.ToProblem(result.ErrorCode);

        var smsId = result.Value;
        var statusUrl = $"{Request.PathBase}/api/sms/{smsId}";

        return Accepted(statusUrl, new SendSmsResponse(smsId, statusUrl));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SmsDetailsResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(clientId))
            return Unauthorized();

        var result = await smsService.GetByIdAsync(id, clientId, cancellationToken);

        if (!result.IsSuccess)
            return this.ToProblem(result.ErrorCode!);

        var message = result.Value;

        return Ok(new SmsDetailsResponse(
            SmsMessageId: message.Id,
            ProcessingStatus: message.ProcessingStatus.ToString(),
            DeliveryStatus: message.DeliveryStatus.ToString(),
            AttemptCount: message.AttemptCount,
            CustomerId: message.CustomerId,
            CustomerName: message.CustomerName,
            RecipientPhoneNumber: message.RecipientPhoneNumber,
            CreditId: message.CreditId,
            CreditNumber: message.CreditNumber,
            CreditAmount: message.CreditAmount,
            CreditCurrency: message.CreditCurrency,
            CreditDueDate: message.CreditDueDate,
            TemplateId: message.TemplateId,
            TemplateName: message.TemplateName,
            Sender: message.Sender,
            Body: message.Body,
            ProviderMessageId: message.ProviderMessageId));
    }
}