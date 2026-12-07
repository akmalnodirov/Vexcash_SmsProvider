using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vexcash.Api.Extensions;
using Vexcash.Application.SmsNotifications;
using Vexcash.Infrastructure.Providers.Bird;

namespace Vexcash.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/webhooks")]
public sealed class BirdWebhookController(
    SmsService smsService,
    WebhookReader webhookReader,
    ISmsProvider smsProvider) : ControllerBase
{
    //TODO IN every method we need to add what it produces later
    [HttpPost("bird")]
    public async Task<ActionResult> Receive(CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, cancellationToken);

        var read = webhookReader.Read(
            Request.Headers["webhook-id"].ToString(),
            Request.Headers["webhook-timestamp"].ToString(),
            Request.Headers["webhook-signature"].ToString(),
            buffer.ToArray());

        if (read.Outcome == BirdWebhookOutcome.InvalidSignature)
            return Unauthorized();

        if (read.Outcome == BirdWebhookOutcome.Malformed)
            return BadRequest();

        if (read.Outcome == BirdWebhookOutcome.Ignored)
            return Ok();

        var update = read.Update!;

        var result = await smsService.ApplyWebhookUpdate(
            smsProvider.Name,
            update.ProviderMessageId,
            update.ProviderStatus,
            update.Status,
            update.OccurredAt,
            cancellationToken);

        return result.IsSuccess ? Ok() : this.ToProblem(result.ErrorCode);
    }
}