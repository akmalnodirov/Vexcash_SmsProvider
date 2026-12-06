using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vexcash.Domain.SmsNotifications;
using Vexcash.Infrastructure.Outbox;

namespace Vexcash.Infrastructure.Persistence.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.HasKey(message => message.Id);

        builder
            .Property(message => message.Id)
            .ValueGeneratedNever();

        builder
            .Property(message => message.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasIndex(message => new { message.Status, message.NextAttemptAt });

        builder.HasIndex(message => new { message.Status, message.PublishedAt });

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_OutboxMessage_AttemptCount",
                """
                "AttemptCount" >= 0
                """);

            table.HasCheckConstraint(
                "CK_OutboxMessage_PublicationState",
                """
                ("Status" = 'Pending' AND "PublishedAt" IS NULL)
                OR
                ("Status" = 'Published' AND "PublishedAt" IS NOT NULL)
                """);
        });

        builder.HasOne<SmsMessage>()
            .WithMany()
            .HasForeignKey(message => message.SmsMessageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}