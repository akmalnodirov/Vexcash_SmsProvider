using Microsoft.EntityFrameworkCore;
using Vexcash.Application.SmsNotifications;
using Vexcash.Infrastructure.Outbox;

namespace Vexcash.Infrastructure.Persistence.Repositories;

public sealed class SmsOutbox(ApplicationDbContext dbContext) : ISmsOutbox
{
    public void AddProcessingRequest(Guid smsMessageId)
    {
        var message = new OutboxMessage(smsMessageId, DateTime.UtcNow);

        dbContext.OutboxMessages.Add(message);
    }

    public void AddProcessingRequest(Guid smsMessageId, DateTime? publishAt = null)
    {
        var message = new OutboxMessage(smsMessageId, DateTime.UtcNow, publishAt);
        dbContext.OutboxMessages.Add(message);
    }

    public Task<List<OutboxMessage>> GetPendingAsync(DateTime now, int batchSize, CancellationToken cancellationToken)
    {
        return dbContext.OutboxMessages
            .Where(message => message.Status == OutboxStatus.Pending && message.NextAttemptAt <= now)
            .OrderBy(message => message.NextAttemptAt)
            .ThenBy(message => message.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
    }
}