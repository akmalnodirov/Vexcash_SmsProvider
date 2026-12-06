namespace Vexcash.Application.SmsNotifications;

public interface ISmsOutbox
{
    void AddProcessingRequest(Guid smsMessageId);

    void AddProcessingRequest(Guid smsMessageId, DateTime? publishAt = null);
}
