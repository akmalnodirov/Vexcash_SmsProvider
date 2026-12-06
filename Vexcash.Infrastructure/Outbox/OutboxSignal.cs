using Vexcash.Application.SmsNotifications;

namespace Vexcash.Infrastructure.Outbox;

public sealed class OutboxSignal : IOutboxSignal, IDisposable
{
    private readonly SemaphoreSlim signal = new(0, 1);
    private readonly Lock sync = new();

    public void Notify()
    {
        lock (sync)
        {
            if (signal.CurrentCount == 0)
                signal.Release();
        }
    }

    public Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        return signal.WaitAsync(timeout, cancellationToken);
    }

    public void Dispose()
    {
        signal.Dispose();
    }
}