using Vexcash.Domain.Common;
using Vexcash.Domain.CreditManagement;

namespace Vexcash.UnitTests;

public class MoneyTests
{
    [Fact]
    public void Create_WithValidEuroAmount_PreservesAmountAndCurrency()
    {
        var result = Money.Create(125.50m, "EUR");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);

        var money = result.Value;
        Assert.Equal(125.50m, money.Amount);
        Assert.Equal("EUR", money.Currency);
    }

    [Fact]
    public void Create_WithUnsupportedCurrency_ReturnsUnsupportedCurrencyError()
    {
        var result = Money.Create(125.50m, "USD");

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorCodes.Money.UnsupportedCurrency, result.ErrorCode);
    }


    [Fact]
    public void Create_WithFractionOfACent_ReturnsInvalidAmountError()
    {
        var result = Money.Create(1000000, "EUR");

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorCodes.Money.InvalidAmount, result.ErrorCode);
    }

    [Theory]
    [InlineData(9_999, false)]
    [InlineData(10_000, true)]
    [InlineData(10_000_000, true)]
    [InlineData(10_000_001, false)]
    public void Create_ChecksCreditAmountBoundaries(int cents, bool expectedSuccess)
    {
        decimal amount = cents / 100m;

        var result = Money.Create(amount, "EUR");

        Assert.Equal(expectedSuccess, result.IsSuccess);
    }
}
