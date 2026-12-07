using Microsoft.EntityFrameworkCore;
using Vexcash.Domain.SmsNotifications;
using Vexcash.Domain.CreditManagement;

namespace Vexcash.Infrastructure.Persistence;

public static class DemoData
{
    public static async Task SeedSmsTemplatesAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken)
    {
        var templates = new[]
        {
            (
                Id: Guid.Parse("00000000-0000-0000-0000-000000000001"),
                Name: "Payment Reminder",
                Body: "Hello {Name}, your payment of {Amount} for loan {CreditNumber} " +
                      "is due on {DueDate}. Thank you, Vexcash."
            ),
            (
                Id: Guid.Parse("00000000-0000-0000-0000-000000000002"),
                Name: "Overdue Payment Notice",
                Body: "Hello {Name}, your payment of {Amount} for loan {CreditNumber} " +
                      "was due on {DueDate}. Please pay the outstanding amount. Vexcash."
            ),
            (
                Id: Guid.Parse("00000000-0000-0000-0000-000000000003"),
                Name: "Termination Notice",
                Body: "Hello {Name}, we have sent you a letter about the termination " +
                      "of your loan agreement {CreditNumber}. Please see the letter for details. Vexcash."
            )
        };

        foreach (var template in templates)
        {
            var exists = await dbContext.SmsTemplates.AnyAsync(item => item.Id == template.Id, cancellationToken);

            if (exists)
                continue;

            var result = SmsTemplate.Create(template.Name, template.Body);

            if (!result.IsSuccess)
                throw new InvalidOperationException($"Invalid demo template '{template.Name}': {result.ErrorCode}");

            var entity = result.Value!;
            dbContext.Entry(entity).Property(item => item.Id).CurrentValue = template.Id;
            dbContext.SmsTemplates.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public static async Task SeedDemoCustomersAsync(
    ApplicationDbContext dbContext,
    CancellationToken cancellationToken)
    {
        if (await dbContext.Customers.AnyAsync(cancellationToken))
            return;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var anna = AddCustomer(dbContext, "Anna Meyer", "+15005550006");
        var jonas = AddCustomer(dbContext, "Jonas Weber", "+15005550007");
        var lena = AddCustomer(dbContext, "Lena Fischer", "+15005550008");

        AddCredit(dbContext, anna, "000123", 500m, today.AddDays(14));
        AddCredit(dbContext, anna, "000124", 1200m, today.AddDays(-10));
        AddCredit(dbContext, jonas, "000125", 750m, today.AddDays(-5));
        AddCredit(dbContext, lena, "000126", 2000m, today.AddDays(-60));

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static Customer AddCustomer(ApplicationDbContext dbContext, string name, string phoneNumber)
    {
        var phone = PhoneNumber.Create(phoneNumber);
        if (!phone.IsSuccess)
            throw new InvalidOperationException($"Invalid demo phone number for '{name}': {phone.ErrorCode}");

        var customer = Customer.Create(name, phone.Value!);
        if (!customer.IsSuccess)
            throw new InvalidOperationException($"Invalid demo customer '{name}': {customer.ErrorCode}");

        dbContext.Customers.Add(customer.Value!);
        return customer.Value!;
    }

    private static void AddCredit(
        ApplicationDbContext dbContext,
        Customer customer,
        string creditNumber,
        decimal amount,
        DateOnly dueDate)
    {
        var number = CreditNumber.Create(creditNumber);
        var money = Money.Create(amount, "EUR");

        if (!number.IsSuccess || !money.IsSuccess)
            throw new InvalidOperationException($"Invalid demo credit '{creditNumber}'.");

        var credit = Credit.Create(customer.Id, number.Value!, money.Value!, dueDate);
        if (!credit.IsSuccess)
            throw new InvalidOperationException($"Invalid demo credit '{creditNumber}': {credit.ErrorCode}");

        dbContext.Credits.Add(credit.Value!);
    }
}