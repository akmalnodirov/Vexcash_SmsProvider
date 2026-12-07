using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Vexcash.Infrastructure.Messaging;

namespace Vexcash.Infrastructure.Outbox;

public sealed class OutboxWorker(
    ConnectionFactory connectionFactory,
    IServiceScopeFactory scopeFactory,
    OutboxSignal signal,
    ILogger<OutboxWorker> logger) : BackgroundService
{
    // Here poll seconds must be in options. It is intentionally written here as hardcoded
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(100);
    private static readonly TimeSpan RecoveryDelay = TimeSpan.FromSeconds(100);

    protected override async Task ExecuteAsync(CancellationToken ctToken)
    {
        while (!ctToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await connectionFactory.CreateConnectionAsync(ctToken);

                await using var channel = await SmsMessaging.OpenPublisherChannelAsync(connection, ctToken);

                await RunPublisherAsync(channel, ctToken);
            }
            catch (OperationCanceledException) when (ctToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox worker failed. Retrying in {Delay}.", RecoveryDelay);
                await Task.Delay(RecoveryDelay, ctToken);
            }
        }
    }

    // OutboxPublisher depends on the scoped ApplicationDbContext, and this worker is a singleton. So our Outbox worker runs once and untill the end of the apps life.
    // A fresh scope per batch gives us a new DbContext each round and disposes it afterwards,
    // so tracked entities don't pile up and one failed save can't break the next batch.
    private async Task RunPublisherAsync(IChannel channel, CancellationToken ctToken)
    {
        while (!ctToken.IsCancellationRequested)
        {
            int publishedCount;

            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                var publisher = scope.ServiceProvider.GetRequiredService<OutboxPublisher>();
                publishedCount = await publisher.PublishBatchAsync(channel, ctToken);
            }

            if (publishedCount == 0)
                await signal.WaitAsync(PollInterval, ctToken);
        }
    }
}