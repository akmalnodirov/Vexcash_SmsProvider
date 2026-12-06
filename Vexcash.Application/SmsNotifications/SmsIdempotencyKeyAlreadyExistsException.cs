namespace Vexcash.Application.SmsNotifications;

public sealed class SmsIdempotencyKeyAlreadyExistsException(Exception innerException)
    : Exception("An SMS already exists for this client and idempotency key.", innerException)
{
}