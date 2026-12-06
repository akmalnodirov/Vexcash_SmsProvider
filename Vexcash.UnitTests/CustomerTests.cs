using Vexcash.Domain.Common;
using Vexcash.Domain.CreditManagement;

namespace Vexcash.UnitTests;

public class CustomerTests
{
    [Fact]
    public void Create_WithValidDetails_TrimsNameAndKeepsPhoneNumber()
    {
        var phone = PhoneNumber.Create("+998901234567").Value;
        Assert.NotNull(phone);

        var result = Customer.Create("  Ali  ", phone);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);

        var customer = result.Value;
        Assert.Equal("Ali", customer.Name);
        Assert.Equal(phone, customer.PhoneNumber);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingName_ReturnsInvalidName(string? name)
    {
        var phone = PhoneNumber.Create("+998901234567").Value;
        Assert.NotNull(phone);

        var result = Customer.Create(name, phone);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Value);
        Assert.Equal(ErrorCodes.Customer.InvalidName, result.ErrorCode);
    }
}
