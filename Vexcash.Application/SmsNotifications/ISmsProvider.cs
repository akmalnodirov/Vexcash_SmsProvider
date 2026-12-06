using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Application.SmsNotifications;

public interface ISmsProvider
{
    string Name { get; }

    string BuildRequest(SmsMessage message);

    Task<SmsSubmissionResult> SendAsync(string requestBody, string providerIdempotencyKey, CancellationToken cancellationToken);

    Task<string?> FindMessageIdAsync(string providerReference, CancellationToken cancellationToken);
}
