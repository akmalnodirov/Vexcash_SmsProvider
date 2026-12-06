using System.Text.RegularExpressions;
using Vexcash.Domain.Common;

namespace Vexcash.Domain.CreditManagement;

public sealed record PhoneNumber
{
    public string Value { get; }

    private PhoneNumber(string value)
    {
        Value = value;
    }

    public static Result<PhoneNumber> Create(string? param)
    {
        string normalized = (param ?? "").Replace(" ", "");

        if (!Regex.IsMatch(normalized, @"\A\+[1-9][0-9]{0,14}\z"))
        {
            return Result<PhoneNumber>.Failure("PhoneNumber.InvalidFormat");
        }

        return Result<PhoneNumber>.Success(new PhoneNumber(normalized));
    }
}
