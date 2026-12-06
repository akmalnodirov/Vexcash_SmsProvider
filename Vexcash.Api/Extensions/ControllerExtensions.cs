using Microsoft.AspNetCore.Mvc;
using Vexcash.Domain.Common;

namespace Vexcash.Api.Extensions;

public static class ControllerExtensions
{
    public static ObjectResult ToProblem(this ControllerBase controller, string? errorCode)
    {
        var statusCode = errorCode switch
        {
            "Credit.NotFound" or "Template.NotFound" => StatusCodes.Status404NotFound,
            "Credit.NotFound" or "Template.NotFound" or "Sms.NotFound" => StatusCodes.Status404NotFound,
            ErrorCodes.Sms.IdempotencyConflict => StatusCodes.Status409Conflict,
            "Template.Inactive" => StatusCodes.Status422UnprocessableEntity,
            _ => throw new InvalidOperationException($"Unmapped error code: {errorCode}")
        };

        return controller.Problem(
            statusCode: statusCode,
            extensions: new Dictionary<string, object?>
            {
                ["errorCode"] = errorCode
            });
    }
}