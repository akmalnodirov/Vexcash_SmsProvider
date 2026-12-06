namespace Vexcash.Domain.SmsNotifications;

public enum SmsDeliveryStatus
{
    NotAvailable,
    AwaitingDelivery,
    Delivered,
    DeliveryFailed,
    Expired
}
