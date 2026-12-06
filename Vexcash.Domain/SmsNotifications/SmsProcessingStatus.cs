namespace Vexcash.Domain.SmsNotifications;

public enum SmsProcessingStatus
{
    Pending,
    Processing,
    RetryPending,
    Submitted,
    Failed,
    UnknownOutcome
}
