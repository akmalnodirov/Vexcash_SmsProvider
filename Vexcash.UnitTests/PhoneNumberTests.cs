using Vexcash.Domain.CreditManagement;

namespace Vexcash.UnitTests;

public class PhoneNumberTests
{
    [Fact]
    public void Create_WithSpaces_ReturnsNormalizedPhoneNumber()
    {
        var result = PhoneNumber.Create("+998 90 123 45 67");

        Assert.True(result.IsSuccess);

        Assert.NotNull(result.Value);

        var phone = result.Value;

        Assert.Equal("+998901234567", phone.Value);
    }

    [Fact]
    public void Create_WithLetters_ReturnsInvalidFormatError()
    {
        var result = PhoneNumber.Create("abc");

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal("PhoneNumber.InvalidFormat", result.ErrorCode);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("998901234567")]
    [InlineData("+0123456789")]
    [InlineData("+1234567890123456")]
    public void Create_WithInvalidInput_ReturnsInvalidFormatError(string? input)
    {
        var result = PhoneNumber.Create(input);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal("PhoneNumber.InvalidFormat", result.ErrorCode);
    }

    [Fact]
    public void Create_WithEquivalentInputs_ProducesEqualPhoneNumbers()
    {
        var spaced = PhoneNumber.Create("+998 90 123 45 67");
        var compact = PhoneNumber.Create("+998901234567");

        Assert.True(spaced.IsSuccess);
        Assert.True(compact.IsSuccess);
        Assert.NotNull(spaced.Value);
        Assert.NotNull(compact.Value);

        Assert.Equal(spaced.Value, compact.Value);
    }
}
