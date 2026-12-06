namespace Vexcash.Domain.Common;

public static class ErrorCodes
{
    public static class Money
    {
        public const string UnsupportedCurrency = "Money.UnsupportedCurrency";
        public const string InvalidAmount = "Money.InvalidAmount";
    }

    public static class PhoneNumber
    {
        public const string InvalidFormat = "PhoneNumber.InvalidFormat";
    }

    public static class CreditNumber
    {
        public const string InvalidFormat = "CreditNumber.InvalidFormat";
    }

    public static class Customer
    {
        public const string InvalidName = "Customer.InvalidName";
    }

    public static class Credit
    {
        public const string InvalidCustomerId = "Credit.InvalidCustomerId";
    }

    public static class SmsTemplate
    {
        public const string InvalidName = "Template.InvalidName";
        public const string InvalidBody = "Template.InvalidBody";
        public const string InvalidPlaceholder = "Template.InvalidPlaceholder";
        public const string Deleted = "Template.Deleted";
    }

    public static class Sms
    {
        public const string IdempotencyConflict = "Sms.IdempotencyConflict";
        public const string SmsNotFound = "Sms.NotFound";
        
    }
}
