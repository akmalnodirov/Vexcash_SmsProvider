using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Vexcash.Domain.CreditManagement;
using Vexcash.Infrastructure.Persistence;
using Vexcash.Infrastructure.Persistence.Repositories;

namespace Vexcash.IntegrationTests.Persistence;

public sealed class CreditLookupTests
{
    [Fact]
    public async Task FindDetailsAsync_ReturnsDetailsForExistingCredit()
    {
        var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.Development.json");
        using var settings = JsonDocument.Parse(File.ReadAllText(settingsPath));

        var connectionString = settings.RootElement
            .GetProperty("ConnectionStrings")
            .GetProperty("DefaultConnection")
            .GetString()
            ?? throw new InvalidOperationException("DefaultConnection is missing.");

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        using var dbContext = new ApplicationDbContext(options);
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var phone = PhoneNumber.Create("+491234567890").Value;
        var customer = Customer.Create("Anna Weber", phone).Value;
        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync();

        var creditNumber = CreditNumber.Create("000042").Value;
        var amount = Money.Create(125.50m, "EUR").Value;
        var dueDate = new DateOnly(2027, 1, 15);
        var credit = Credit.Create(customer.Id, creditNumber, amount, dueDate).Value;
        dbContext.Credits.Add(credit);
        await dbContext.SaveChangesAsync();

        dbContext.ChangeTracker.Clear();

        var lookup = new CreditLookup(dbContext);
        var details = await lookup.FindDetailsAsync(credit.Id, CancellationToken.None);

        Assert.NotNull(details);
        Assert.Equal(customer.Id, details.CustomerId);
        Assert.Equal("Anna Weber", details.CustomerName);
        Assert.Equal("+491234567890", details.PhoneNumber);
        Assert.Equal(credit.Id, details.CreditId);
        Assert.Equal("000042", details.CreditNumber);
        Assert.Equal(125.50m, details.Amount);
        Assert.Equal("EUR", details.Currency);
        Assert.Equal(dueDate, details.DueDate);
    }
}