namespace Vexcash.Infrastructure.Providers.Bird;

public class BirdOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string WebhookSigningSecret { get; set; } = string.Empty;
}
