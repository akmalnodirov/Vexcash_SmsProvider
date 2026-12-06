using System.Text.Json;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Providers;

internal static class SmsRequestBody
{
    public static string Build(SmsMessage message)
    {
        return JsonSerializer.Serialize(new
        {
            from = message.Sender,
            to = message.RecipientPhoneNumber,
            text = message.Body,
            category = "transactional",
            reference = message.ProviderReference
        });
    }
}