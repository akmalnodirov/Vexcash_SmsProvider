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
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(100);
    private static readonly TimeSpan RecoveryDelay = TimeSpan.FromSeconds(100);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = await connectionFactory.CreateConnectionAsync(stoppingToken);

                await using var channel = await SmsMessaging.OpenPublisherChannelAsync(connection, stoppingToken);

                await RunPublisherAsync(channel, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox worker failed. Retrying in {Delay}.", RecoveryDelay);
                await Task.Delay(RecoveryDelay, stoppingToken);
            }
        }
    }

    private async Task RunPublisherAsync(IChannel channel, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            int publishedCount;

            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                var publisher = scope.ServiceProvider.GetRequiredService<OutboxPublisher>();
                publishedCount = await publisher.PublishBatchAsync(channel, stoppingToken);
            }

            if (publishedCount == 0)
                await signal.WaitAsync(PollInterval, stoppingToken);
        }
    }
}