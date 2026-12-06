using Microsoft.EntityFrameworkCore;
using Vexcash.Application.SmsNotifications;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Persistence.Repositories;

public sealed class SmsMessageRepository(ApplicationDbContext dbContext) : ISmsMessageRepository
{
    public Task<SmsMessage?> FindByIdempotencyKeyAsync(
    string clientId,
    string idempotencyKey,
    CancellationToken cancellationToken)
    {
        return dbContext.SmsMessages
            .AsNoTracking()
            .SingleOrDefaultAsync(
                message => message.ClientId == clientId && message.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public void Add(SmsMessage message)
    {
        dbContext.SmsMessages.Add(message);
    }

    public void AddHistory(SmsMessageHistory history)
    {
        dbContext.SmsMessageHistory.Add(history);
    }

    public Task<SmsMessage?> FindByIdAsync(Guid smsMessageId, string clientId, CancellationToken cancellationToken)
    {
        return dbContext.SmsMessages
            .AsNoTracking()
            .SingleOrDefaultAsync(message => message.Id == smsMessageId && message.ClientId == clientId, cancellationToken);
    }

    public async Task<SmsMessage?> FindForProcessingAsync(Guid smsMessageId, CancellationToken cancellationToken)
    {
        return await dbContext.SmsMessages.SingleOrDefaultAsync(message => message.Id == smsMessageId, cancellationToken);
    }

    public async Task<List<Guid>> GetRecoveryIdsAsync(CancellationToken cancellationToken)
    {
        return await dbContext.SmsMessages
            .Where(message =>
                message.ProcessingStatus == SmsProcessingStatus.Processing || message.ProcessingStatus == SmsProcessingStatus.UnknownOutcome)
            .Select(message => message.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<SmsMessage?> FindByProviderMessageIdAsync(string provider, string providerMessageId, CancellationToken cancellationToken)
    {
        return dbContext.SmsMessages
            .SingleOrDefaultAsync(message => message.Provider == provider && message.ProviderMessageId == providerMessageId, cancellationToken);
    }
}
