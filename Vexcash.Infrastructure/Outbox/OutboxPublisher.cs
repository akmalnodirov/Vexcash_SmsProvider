using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using Vexcash.Infrastructure.Messaging;
using Vexcash.Infrastructure.Persistence;
using Vexcash.Infrastructure.Persistence.Repositories;

namespace Vexcash.Infrastructure.Outbox;

public sealed class OutboxPublisher(SmsOutbox smsOutbox, ApplicationDbContext dbContext)
{
    private static async Task PublishOneAsync(OutboxMessage message, ApplicationDbContext dbContext, IChannel channel, CancellationToken cancellationToken)
    {
        message.StartPublishAttempt(DateTime.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        var command = new SendSmsCommand(message.SmsMessageId);

        try
        {
            await SmsMessaging.PublishSendCommandAsync(channel, message.Id, command, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            var nextAttemptAt = DateTime.UtcNow.AddSeconds(30);
            message.ScheduleRetry(nextAttemptAt, ex.GetType().Name);
            await dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }

        message.MarkPublished(DateTime.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> PublishBatchAsync(IChannel channel, CancellationToken cancellationToken)
    {
        const int batchSize = 20;

        var messages = await smsOutbox.GetPendingAsync(DateTime.UtcNow, batchSize, cancellationToken);

        foreach (var message in messages)
        {
            await PublishOneAsync(message, dbContext, channel, cancellationToken);
        }

        return messages.Count;
    }
}