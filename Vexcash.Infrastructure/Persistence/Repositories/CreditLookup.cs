using Microsoft.EntityFrameworkCore;
using Vexcash.Application.CreditManagement;

namespace Vexcash.Infrastructure.Persistence.Repositories;

public sealed class CreditLookup(ApplicationDbContext dbContext) : ICreditLookup
{
    public Task<CreditSmsDetails?> FindDetailsAsync(Guid creditId, CancellationToken cancellationToken)
    {
        return dbContext.Credits
            .Where(credit => credit.Id == creditId && !credit.IsDeleted)
            .Join(
                dbContext.Customers.Where(customer => !customer.IsDeleted),
                credit => credit.CustomerId,
                customer => customer.Id,
                (credit, customer) => new CreditSmsDetails(
                    customer.Id,
                    customer.Name,
                    customer.PhoneNumber.Value,
                    credit.Id,
                    credit.CreditNumber.Value,
                    credit.Amount.Amount,
                    credit.Amount.Currency,
                    credit.DueDate))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<Guid?> FindIdByCreditNumberAsync(string creditNumber, CancellationToken cancellationToken)
    {
        var number = creditNumber.Trim();

        return dbContext.Credits
            .Where(credit => credit.CreditNumber.Value == number && !credit.IsDeleted)
            .Join(
                dbContext.Customers.Where(customer => !customer.IsDeleted),
                credit => credit.CustomerId,
                customer => customer.Id,
                (credit, customer) => (Guid?)credit.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }
}