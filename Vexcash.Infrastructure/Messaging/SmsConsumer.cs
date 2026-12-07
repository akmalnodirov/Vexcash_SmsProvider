using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Vexcash.Application.SmsNotifications;

namespace Vexcash.Infrastructure.Messaging;

public sealed class SmsConsumer(
    IServiceScopeFactory scopeFactory,
    ConnectionFactory connectionFactory,
    ILogger<SmsConsumer> logger) : BackgroundService
{

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var reconnectDelay = TimeSpan.FromSeconds(5);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSessionAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "SMS consumer session failed.");
            }

            await Task.Delay(reconnectDelay, stoppingToken);
        }
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken cancellationToken)
    {
        var smsMessageId = SmsMessaging.ReadSmsMessageId(delivery.Body);

        if (smsMessageId is null)
        {
            await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, cancellationToken: cancellationToken);

            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var processor = scope.ServiceProvider.GetRequiredService<SmsProcessor>();

        var status = await processor.ProcessAsync(smsMessageId.Value, cancellationToken);

        if (status is null)
        {
            await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, cancellationToken: cancellationToken);

            return;
        }

        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
    }

    private async Task<string> StartConsumingAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += (_, delivery) => HandleDeliveryAsync(channel, delivery, cancellationToken);

        return await channel.BasicConsumeAsync(
            queue: SmsMessaging.Queue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);
    }

    private async Task RunSessionAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.CreateConnectionAsync(cancellationToken);

        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await SmsMessaging.EnsureQueuesExistAsync(channel, cancellationToken);
        await RecoverMessagesAsync(cancellationToken);

        var sessionEnded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        channel.ChannelShutdownAsync += (_, _) =>
        {
            sessionEnded.TrySetResult();
            return Task.CompletedTask;
        };

        channel.CallbackExceptionAsync += (_, args) =>
        {
            sessionEnded.TrySetException(args.Exception);
            return Task.CompletedTask;
        };

        await StartConsumingAsync(channel, cancellationToken);
        await sessionEnded.Task.WaitAsync(cancellationToken);
    }

    private async Task RecoverMessagesAsync(CancellationToken cancellationToken)
    {
        List<Guid> messageIds;

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISmsMessageRepository>();
            messageIds = await repository.GetRecoveryIdsAsync(cancellationToken);
        }

        foreach (var messageId in messageIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<SmsProcessor>();
                await processor.RecoverAsync(messageId, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Recovery failed for SMS {SmsMessageId}.", messageId);
            }
        }
    }
}