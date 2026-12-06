namespace Vexcash.Application.CreditManagement;

public sealed record CreditSmsDetails(
     Guid CustomerId,
     string CustomerName,
     string PhoneNumber,
     Guid CreditId,
     string CreditNumber,
     decimal Amount,
     string Currency,
     DateOnly DueDate);
