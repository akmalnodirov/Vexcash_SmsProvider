using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;
using Vexcash.Application.SmsNotifications;
using Vexcash.Domain.CreditManagement;
using Vexcash.Domain.SmsNotifications;
using Vexcash.Infrastructure.Outbox;
using Vexcash.Infrastructure.Persistence;
using Vexcash.Infrastructure.Persistence.Repositories;
using Vexcash.Infrastructure.Providers.Bird;

namespace Vexcash.IntegrationTests.SmsNotifications;

public sealed class SmsServiceTests
{
    [Fact]
    public async Task AcceptAsync_SavesMessageHistoryAndOutboxRequest()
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

        await using var dbContext = new ApplicationDbContext(options);
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var phoneDigits = Random.Shared.NextInt64(1_000_000_000, 10_000_000_000);
        var phone = PhoneNumber.Create($"+49{phoneDigits}").Value;
        var customer = Customer.Create("Anna Weber", phone).Value;

        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync();

        var creditNumber = CreditNumber.Create($"CR-{Guid.NewGuid():N}").Value;
        var amount = Money.Create(125.50m, "EUR").Value;
        var dueDate = new DateOnly(2027, 1, 15);
        var credit = Credit.Create(customer.Id, creditNumber, amount, dueDate).Value;

        dbContext.Credits.Add(credit);
        await dbContext.SaveChangesAsync();

        var templateId = Guid.NewGuid();
        var templateName = $"Reminder-{templateId:N}";
        var templateBody = "Hello {Name}, this is a reminder for credit {CreditNumber}.";

        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "SmsTemplate" ("Id", "Name", "Body", "IsActive", "IsDeleted")
            VALUES ({templateId}, {templateName}, {templateBody}, TRUE, FALSE)
            """);

        using var httpClient = new HttpClient();

        var birdOptions = Options.Create(new BirdOptions
        {
            BaseUrl = "https://bird.test/",
            ApiKey = string.Empty
        });

        var service = new SmsService(
            new SmsMessageRepository(dbContext),
            new CreditLookup(dbContext),
            new SmsTemplateRepository(dbContext),
            new SmsOutbox(dbContext),
            dbContext,
            new BirdSmsProvider(httpClient, birdOptions));

        var request = new AcceptSmsRequest(
            credit.Id,
            templateId,
            "integration-test",
            Guid.NewGuid().ToString("N"));

        var result = await service.AcceptAsync(
            request,
            sender: "Vexcash",
            cancellationToken: CancellationToken.None);

        Assert.True(result.IsSuccess);
        var smsId = result.Value;

        var duplicateResult = await service.AcceptAsync(request, sender: "Vexcash", cancellationToken: CancellationToken.None);

        Assert.True(duplicateResult.IsSuccess);
        Assert.Equal(smsId, duplicateResult.Value);

        var message = await dbContext.SmsMessages
            .AsNoTracking()
            .SingleAsync(message => message.Id == smsId);

        var history = await dbContext.SmsMessageHistory
            .AsNoTracking()
            .SingleAsync(entry => entry.SmsMessageId == smsId);

        var outboxMessage = await dbContext.OutboxMessages
            .AsNoTracking()
            .SingleAsync(entry => entry.SmsMessageId == smsId);

        Assert.Equal("Bird", message.Provider);
        Assert.Equal(SmsProcessingStatus.Pending, message.ProcessingStatus);
        Assert.Equal(credit.Id, message.CreditId);
        Assert.Equal(templateId, message.TemplateId);
        Assert.Equal(phone.Value, message.RecipientPhoneNumber);
        Assert.Equal(
            $"Hello Anna Weber, this is a reminder for credit {creditNumber.Value}.",
            message.Body);

        Assert.Equal(SmsHistoryEventType.MessageCreated, history.EventType);
        Assert.Equal(OutboxStatus.Pending, outboxMessage.Status);
        Assert.Equal(0, outboxMessage.AttemptCount);
        Assert.Null(outboxMessage.PublishedAt);
    }
}