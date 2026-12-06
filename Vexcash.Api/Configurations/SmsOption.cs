namespace Vexcash.Api.Configurations;

public sealed class SmsOptions
{
    public string Sender { get; init; } = string.Empty;
    public string Provider { get; init; } = string.Empty;
}