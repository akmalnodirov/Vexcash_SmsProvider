using Microsoft.EntityFrameworkCore;
using Vexcash.Domain.CreditManagement;
using Vexcash.Infrastructure.Persistence;

namespace Vexcash.IntegrationTests.Persistence;

public sealed class ApplicationDbContextTests
{
    [Fact]
    public void CanBuildModel()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=vexcash_model_check")
            .Options;

        using var dbContext = new ApplicationDbContext(options);

        var creditEntity = dbContext.Model.FindEntityType(typeof(Credit));

        Assert.NotNull(creditEntity);
    }
}