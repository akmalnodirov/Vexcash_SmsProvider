using Vexcash.Domain.Common;
using Vexcash.Domain.CreditManagement;

namespace Vexcash.UnitTests;

public class CreditNumberTests
{
    [Fact]
    public void Create_WithSurroundingSpaces_TrimsAndPreservesLeadingZeros()
    {
        var result = CreditNumber.Create("  000123  ");

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("000123", result.Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingCreditNumber_ReturnsInvalidFormat(string? input)
    {
        var result = CreditNumber.Create(input);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorCodes.CreditNumber.InvalidFormat, result.ErrorCode);
    }

    [Theory]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Create_EnforcesMaximumLength(int length, bool expectedSuccess)
    {
        string input = new('A', length);

        var result = CreditNumber.Create(input);

        Assert.Equal(expectedSuccess, result.IsSuccess);
    }
}
