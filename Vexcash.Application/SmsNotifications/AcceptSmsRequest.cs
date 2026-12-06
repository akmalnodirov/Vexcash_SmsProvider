using System.Security.Cryptography;
using System.Text;

namespace Vexcash.Application.SmsNotifications;

public sealed record AcceptSmsRequest(
    Guid CreditId,
    Guid TemplateId,
    string ClientId,
    string IdempotencyKey)
{
    public string ComputeRequestHash()
    {
        var input = $"{CreditId:N}|{TemplateId:N}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash);
    }
}
