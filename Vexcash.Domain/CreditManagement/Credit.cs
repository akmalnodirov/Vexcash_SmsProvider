using Vexcash.Domain.Common;

namespace Vexcash.Domain.CreditManagement;

public sealed class Credit : BaseEntity
{
    public Guid CustomerId { get; private set; }
    public CreditNumber CreditNumber { get; private set; }
    public Money Amount { get; private set; }
    public DateOnly DueDate { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private Credit(Guid customerId, CreditNumber creditNumber, Money amount, DateOnly dueDate)
    {
        CustomerId = customerId;
        CreditNumber = creditNumber;
        Amount = amount;
        DueDate = dueDate;
    }

    private Credit()
    {
        CreditNumber = null!;
        Amount = null!;
    }

    public static Result<Credit> Create(
        Guid customerId,
        CreditNumber creditNumber,
        Money amount,
        DateOnly dueDate)
    {
        ArgumentNullException.ThrowIfNull(creditNumber);
        ArgumentNullException.ThrowIfNull(amount);

        if (customerId == Guid.Empty)
        {
            return Result<Credit>.Failure(ErrorCodes.Credit.InvalidCustomerId);
        }

        var credit = new Credit(customerId, creditNumber, amount, dueDate);

        return Result<Credit>.Success(credit);
    }

    public void Update(CreditNumber creditNumber, Money amount, DateOnly dueDate)
    {
        ArgumentNullException.ThrowIfNull(creditNumber);
        ArgumentNullException.ThrowIfNull(amount);

        CreditNumber = creditNumber;
        Amount = amount;
        DueDate = dueDate;
    }

    public void SoftDelete(DateTime deletedAt)
    {
        if (IsDeleted)
            return;

        if (deletedAt.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Deletion time must be UTC.", nameof(deletedAt));

        IsDeleted = true;
        DeletedAt = deletedAt.ToUniversalTime();
    }
}
