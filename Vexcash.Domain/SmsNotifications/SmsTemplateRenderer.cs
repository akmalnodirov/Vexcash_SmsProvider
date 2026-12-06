using System.Text.RegularExpressions;

namespace Vexcash.Domain.SmsNotifications;

public static class SmsTemplateRenderer
{
    public static string Render(
        SmsTemplate template,
        string customerName,
        string creditNumber,
        decimal amount,
        string currency,
        DateOnly dueDate)
    {
        return Regex.Replace(template.Body, @"\{[^{}]+\}", match => match.Value switch
        {
            "{Name}" => customerName,
            "{CreditNumber}" => creditNumber,
            "{Amount}" => $"{amount:F2} {currency}",
            "{DueDate}" => $"{dueDate:d}",
            _ => throw new InvalidOperationException($"Unknown placeholder: {match.Value}")
        });
    }
}
