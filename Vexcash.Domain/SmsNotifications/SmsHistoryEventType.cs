namespace Vexcash.Domain.SmsNotifications;

public enum SmsHistoryEventType
{
    MessageCreated = 0,
    AttemptStarted = 1,
    RetryScheduled = 4,
    OutcomeUnknown = 5,
    SubmissionConfirmed = 6,
    SubmissionFailed = 7,
    DeliveryStatusChanged = 8
}
