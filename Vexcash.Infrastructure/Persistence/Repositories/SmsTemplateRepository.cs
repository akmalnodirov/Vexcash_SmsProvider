using Microsoft.EntityFrameworkCore;
using Vexcash.Application.SmsNotifications;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Persistence.Repositories;

public sealed class SmsTemplateRepository(ApplicationDbContext dbContext) : ISmsTemplateRepository
{
    public Task<SmsTemplate?> FindByIdAsync(Guid templateId, CancellationToken cancellationToken)
    {
        return dbContext.Set<SmsTemplate>()
            .AsNoTracking()
            .SingleOrDefaultAsync(template => template.Id == templateId, cancellationToken);
    }
}
