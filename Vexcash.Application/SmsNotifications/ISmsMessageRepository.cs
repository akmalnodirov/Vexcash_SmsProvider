using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Application.SmsNotifications;

public interface ISmsMessageRepository
{
    Task<SmsMessage?> FindByIdempotencyKeyAsync(string clientId, string idempotencyKey, CancellationToken cancellationToken);

    void Add(SmsMessage message);

    void AddHistory(SmsMessageHistory history);

    Task<SmsMessage?> FindByIdAsync(Guid smsMessageId, string clientId, CancellationToken cancellationToken);

    Task<SmsMessage?> FindForProcessingAsync(Guid smsMessageId, CancellationToken cancellationToken);

    Task<List<Guid>> GetRecoveryIdsAsync(CancellationToken cancellationToken);

    Task<SmsMessage?> FindByProviderMessageIdAsync(string provider, string providerMessageId, CancellationToken cancellationToken);
}
