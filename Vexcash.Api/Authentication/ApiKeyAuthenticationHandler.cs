using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Vexcash.Api.Authentication;

public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IConfiguration configuration) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiKey";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var headerValues))
            return Task.FromResult(AuthenticateResult.NoResult());

        if (headerValues.Count != 1 || string.IsNullOrWhiteSpace(headerValues[0]))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));

        var expectedKey = configuration["ApiClient:Key"];
        var clientId = configuration["ApiClient:Id"];

        if (string.IsNullOrWhiteSpace(expectedKey) || string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException("ApiClient:Key and ApiClient:Id are required.");

        var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
        var suppliedBytes = Encoding.UTF8.GetBytes(headerValues[0]!);

        if (!CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, clientId)], Scheme.Name);

        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}