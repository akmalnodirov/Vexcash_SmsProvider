using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using System.Text.Json;

namespace Vexcash.Infrastructure.Messaging;

public static class SmsMessaging
{
    public const string Exchange = "sms.exchange";
    public const string RoutingKey = "sms.send";
    public const string Queue = "sms.send.queue";

    public const string DeadLetterExchange = "sms.dlx";
    public const string DeadLetterRoutingKey = "sms.dead";
    public const string DeadLetterQueue = "sms.dead.queue";

    public static ConnectionFactory CreateConnectionFactory(RabbitMqOptions options)
    {
        return new ConnectionFactory
        {
            HostName = options.HostName,
            Port = options.Port,
            UserName = options.UserName,
            Password = options.Password
        };
    }

    internal static async Task PublishSendCommandAsync(
        IChannel channel,
        Guid outboxMessageId,
        SendSmsCommand command,
        CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(command);

        var properties = new BasicProperties
        {
            MessageId = outboxMessageId.ToString(),
            ContentType = "application/json",
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: Exchange,
            routingKey: RoutingKey,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }

    public static async Task<IChannel> OpenPublisherChannelAsync(IConnection connection, CancellationToken cancellationToken)
    {
        var options = new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);

        var channel = await connection.CreateChannelAsync(options, cancellationToken);

        try
        {
            await EnsureQueuesExistAsync(channel, cancellationToken);
            return channel;
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }
    }

    public static async Task EnsureQueuesExistAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            exchange: DeadLetterExchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: DeadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "classic"
            },
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: DeadLetterQueue,
            exchange: DeadLetterExchange,
            routingKey: DeadLetterRoutingKey,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: Exchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: Queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "classic",
                ["x-single-active-consumer"] = true,
                ["x-dead-letter-exchange"] = DeadLetterExchange,
                ["x-dead-letter-routing-key"] = DeadLetterRoutingKey
            },
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            queue: Queue,
            exchange: Exchange,
            routingKey: RoutingKey,
            cancellationToken: cancellationToken);
    }

    public static Guid? ReadSmsMessageId(ReadOnlyMemory<byte> body)
    {
        try
        {
            var command = JsonSerializer.Deserialize<SendSmsCommand>(body.Span);

            if (command is null || command.SmsMessageId == Guid.Empty)
                return null;

            return command.SmsMessageId;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
