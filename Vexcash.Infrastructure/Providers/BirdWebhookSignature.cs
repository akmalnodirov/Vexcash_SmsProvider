using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Vexcash.Infrastructure.Providers;

public static class BirdWebhookSignature
{
    public static bool IsValid(
        string signingSecret,
        string webhookId,
        string timestamp,
        string signatureHeader,
        ReadOnlySpan<byte> rawBody)
    {
        const string secretPrefix = "whsec_";

        if (!signingSecret.StartsWith(secretPrefix, StringComparison.Ordinal))
            return false;

        var key = Convert.FromBase64String(signingSecret[secretPrefix.Length..]);
        if (key.Length == 0)
            return false;

        var expected = ComputeSignature(key, webhookId, timestamp, rawBody);

        foreach (var signature in signatureHeader.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var received = Encoding.UTF8.GetBytes(signature);

            if (CryptographicOperations.FixedTimeEquals(expected, received))
                return true;
        }

        return false;
    }

    private static byte[] ComputeSignature(byte[] key, string webhookId, string timestamp, ReadOnlySpan<byte> rawBody)
    {
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, key);

        hmac.AppendData(Encoding.UTF8.GetBytes($"{webhookId}.{timestamp}."));
        hmac.AppendData(rawBody);

        var hash = hmac.GetHashAndReset();
        var signature = "v1," + Convert.ToBase64String(hash);

        return Encoding.UTF8.GetBytes(signature);
    }
}