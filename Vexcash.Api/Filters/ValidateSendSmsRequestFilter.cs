using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Vexcash.Api.Requests;

namespace Vexcash.Api.Filters;

public sealed class ValidateSendSmsRequestFilter(IValidator<SendSmsRequest> validator) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var request = context.ActionArguments.Values.OfType<SendSmsRequest>().Single();
        var validation = await validator.ValidateAsync(
            request,
            context.HttpContext.RequestAborted);

        foreach (var error in validation.Errors)
            context.ModelState.AddModelError(error.PropertyName, error.ErrorMessage);

        var keys = context.HttpContext.Request.Headers["Idempotency-Key"];

        if (keys.Count != 1 || string.IsNullOrWhiteSpace(keys[0]) || keys[0]!.Length > 200)
        {
            context.ModelState.AddModelError(
                "Idempotency-Key",
                "Supply one nonblank Idempotency-Key header of at most 200 characters.");
        }

        if (!context.ModelState.IsValid)
        {
            var controller = (ControllerBase)context.Controller;
            context.Result = controller.ValidationProblem(context.ModelState);
            return;
        }

        await next();
    }
}