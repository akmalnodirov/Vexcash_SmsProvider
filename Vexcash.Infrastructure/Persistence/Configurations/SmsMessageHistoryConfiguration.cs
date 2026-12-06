using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Persistence.Configurations;

public class SmsMessageHistoryConfiguration : IEntityTypeConfiguration<SmsMessageHistory>
{
    public void Configure(EntityTypeBuilder<SmsMessageHistory> builder)
    {
        builder.Property(history => history.EventType)
            .HasConversion<string>();

        builder.HasOne<SmsMessage>()
            .WithMany()
            .HasForeignKey(history => history.SmsMessageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
