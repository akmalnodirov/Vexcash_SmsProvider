using FluentValidation;

namespace Vexcash.Api.Requests;

public sealed class SendSmsRequestValidator : AbstractValidator<SendSmsRequest>
{
    public SendSmsRequestValidator()
    {
        RuleFor(request => request.CreditId)
            .NotEmpty()
            .WithMessage("Credit ID is required.");

        RuleFor(request => request.TemplateId)
            .NotEmpty()
            .WithMessage("Template ID is required.");
    }
}