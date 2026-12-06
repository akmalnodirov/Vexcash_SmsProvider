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

    public static async Task SeedDemoCreditAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken)
    {
        const string demoCreditNumber = "000123";

        var exists = await dbContext.Credits.AnyAsync(credit => credit.CreditNumber.Value == demoCreditNumber, cancellationToken);

        if (exists)
            return;

        var phone = PhoneNumber.Create("+12025550123");
        var number = CreditNumber.Create(demoCreditNumber);
        var amount = Money.Create(500m, "EUR");

        if (!phone.IsSuccess || !number.IsSuccess || !amount.IsSuccess)
            throw new InvalidOperationException("The demo credit contains invalid seed values.");

        var customer = Customer.Create("Anna Meyer", phone.Value!);

        if (!customer.IsSuccess)
            throw new InvalidOperationException($"Invalid demo customer: {customer.ErrorCode}");

        var demoCustomer = customer.Value!;
        var dueDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(14);
        var credit = Credit.Create(demoCustomer.Id, number.Value!, amount.Value!, dueDate);

        if (!credit.IsSuccess)
            throw new InvalidOperationException($"Invalid demo credit: {credit.ErrorCode}");

        dbContext.Customers.Add(demoCustomer);
        dbContext.Credits.Add(credit.Value!);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}