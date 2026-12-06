using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vexcash.Domain.CreditManagement;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Persistence.Configurations;

public sealed class SmsMessageConfiguration : IEntityTypeConfiguration<SmsMessage>
{
    public void Configure(EntityTypeBuilder<SmsMessage> builder)
    {

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_sms_messages_attempt_count",
                "\"AttemptCount\" >= 0");

            table.HasCheckConstraint(
                "ck_sms_messages_body",
                "btrim(\"Body\") <> ''");

            table.HasCheckConstraint(
                "ck_sms_messages_processing_status",
                "\"ProcessingStatus\" IN ('Pending', 'Processing', 'RetryPending', " +
                "'Submitted', 'Failed', 'UnknownOutcome')");

            table.HasCheckConstraint(
                "ck_sms_messages_delivery_status",
                "\"DeliveryStatus\" IN ('NotAvailable', 'AwaitingDelivery', " +
                "'Delivered', 'DeliveryFailed', 'Expired')");
        });

        builder
            .HasIndex(message => new { message.ClientId, message.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("ux_sms_messages_client_id_idempotency_key");

        builder
            .Property(message => message.ProcessingStatus)
            .HasConversion<string>();

        builder
            .Property(message => message.DeliveryStatus)
            .HasConversion<string>();

        builder
            .HasIndex(message => new { message.Provider, message.ProviderMessageId })
            .IsUnique()
            .HasDatabaseName("ux_sms_messages_provider_message_id");

        builder
            .HasIndex(message => new { message.Provider, message.ProviderIdempotencyKey })
            .IsUnique()
            .HasDatabaseName("ux_sms_messages_provider_idempotency_key");

        builder
            .Property(message => message.CreditAmount)
            .HasPrecision(18, 2);

        builder.HasIndex(message => new { message.ProcessingStatus, message.NextAttemptAt });

        builder
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(message => message.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<Credit>()
            .WithMany()
            .HasForeignKey(message => new { message.CreditId, message.CustomerId })
            .HasPrincipalKey(credit => new { credit.Id, credit.CustomerId })
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne<SmsTemplate>()
            .WithMany()
            .HasForeignKey(message => message.TemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .Property<uint>("xmin")
            .IsRowVersion();
    }
}
