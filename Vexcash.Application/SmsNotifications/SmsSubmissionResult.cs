namespace Vexcash.Application.SmsNotifications;

public abstract record SmsSubmissionResult
{
    private SmsSubmissionResult() { }

    public sealed record Submitted(string ProviderMessageId) : SmsSubmissionResult;

    public sealed record PermanentFailure(string ErrorCode, string ErrorMessage) : SmsSubmissionResult;

    public sealed record UnknownOutcome(string ErrorCode, string ErrorMessage) : SmsSubmissionResult;

    public sealed record RetryableFailure(string ErrorCode, string ErrorMessage, DateTime? RetryAfterUtc = null) : SmsSubmissionResult;
}