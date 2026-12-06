using Vexcash.Domain.Common;

namespace Vexcash.Domain.CreditManagement;

public record CreditNumber
{
    public string Value { get; }
        
    private CreditNumber(string value)
    {
        Value = value;
    }

    public static Result<CreditNumber> Create(string? input)
    {
        const int maxLength = 100;

        string? value = input?.Trim();

        if (string.IsNullOrEmpty(value) || value.Length > maxLength)
        {
            return Result<CreditNumber>.Failure(ErrorCodes.CreditNumber.InvalidFormat);
        }

        return Result<CreditNumber>.Success(new CreditNumber(value));
    }
}
