using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Application.SmsNotifications;

public interface ISmsTemplateRepository
{
    Task<SmsTemplate?> FindByIdAsync(
      Guid templateId,
      CancellationToken cancellationToken);
}
