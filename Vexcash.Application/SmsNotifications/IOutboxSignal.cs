namespace Vexcash.Application.SmsNotifications;

public interface IOutboxSignal
{
    void Notify();
}
