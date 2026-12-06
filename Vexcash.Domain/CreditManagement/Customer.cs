using Vexcash.Domain.Common;

namespace Vexcash.Domain.CreditManagement;

public sealed class Customer : BaseEntity
{
    public string Name { get; private set; }
    public PhoneNumber PhoneNumber { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private Customer(string name, PhoneNumber phoneNumber)
    {
        Name = name;
        PhoneNumber = phoneNumber;
    }

    private Customer()
    {
        Name = null!;
        PhoneNumber = null!;
    }

    //Why we are using this method, instead of setter with validations ?
    // The reason is that we want to return a Result object instead of simply returning an exception.

    public static Result<Customer> Create(string? name, PhoneNumber phoneNumber)
    {
        ArgumentNullException.ThrowIfNull(phoneNumber);

        const int maxNameLength = 200;
        string? trimmedName = name?.Trim();

        if (string.IsNullOrEmpty(trimmedName) || trimmedName.Length > maxNameLength)
        {
            return Result<Customer>.Failure(ErrorCodes.Customer.InvalidName);
        }

        var customer = new Customer(trimmedName, phoneNumber);
        return Result<Customer>.Success(customer);
    }

    public Result Rename(string? name)
    {
        string trimmedName = (name ?? string.Empty).Trim();

        if (!IsValidName(trimmedName))
        {
            return Result.Failure(ErrorCodes.Customer.InvalidName);
        }

        Name = trimmedName;
        return Result.Success();
    }

    private static bool IsValidName(string trimmedName)
    {
        const int maxNameLength = 200;
        return trimmedName.Length >= 1 && trimmedName.Length <= maxNameLength;
    }

    public void ChangePhoneNumber(PhoneNumber phoneNumber)
    {
        ArgumentNullException.ThrowIfNull(phoneNumber);
        PhoneNumber = phoneNumber;
    }

    public void SoftDelete(DateTime deletedAtUtc)
    {
        if (IsDeleted)
            return;

        IsDeleted = true;
        DeletedAt = deletedAtUtc;
    }
}
