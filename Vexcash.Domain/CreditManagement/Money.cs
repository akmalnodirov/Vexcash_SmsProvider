using Vexcash.Domain.Common;

namespace Vexcash.Domain.CreditManagement;

public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    private const decimal MinCreditAmount = 100m;
    private const decimal MaxCreditAmount = 100_000m;

    private Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Result<Money> Create(decimal amount, string currency)
    {
        if(currency != "EUR")
        {
            return Result<Money>.Failure(ErrorCodes.Money.UnsupportedCurrency);
        }

        if (amount < MinCreditAmount || amount > MaxCreditAmount)
        {
            return Result<Money>.Failure(ErrorCodes.Money.InvalidAmount);
        }

        if (amount != decimal.Round(amount, 2))
        {
            return Result<Money>.Failure(ErrorCodes.Money.InvalidAmount);
        }

        return Result<Money>.Success(new Money(amount, currency));
    }
}
