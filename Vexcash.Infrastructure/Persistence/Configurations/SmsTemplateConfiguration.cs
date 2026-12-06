using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vexcash.Domain.SmsNotifications;

namespace Vexcash.Infrastructure.Persistence.Configurations;

public sealed class SmsTemplateConfiguration : IEntityTypeConfiguration<SmsTemplate>
{
    public void Configure(EntityTypeBuilder<SmsTemplate> builder)
    {
        builder.Property(template => template.Id)
            .ValueGeneratedNever();

        builder.Property(template => template.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(template => template.Body)
            .IsRequired();

        builder.Property<string>("NormalizedName")
            .HasComputedColumnSql("lower(\"Name\")", stored: true);

        builder.HasIndex("NormalizedName")
            .IsUnique()
            .HasDatabaseName("ux_sms_templates_normalized_name");

        builder.HasQueryFilter(template => !template.IsDeleted);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "ck_sms_templates_name",
                "\"Name\" <> '' AND \"Name\" = btrim(\"Name\")");

            table.HasCheckConstraint(
                "ck_sms_templates_body",
                "btrim(\"Body\") <> ''");

            table.HasCheckConstraint(
                "ck_sms_templates_deleted_inactive",
                "NOT \"IsDeleted\" OR NOT \"IsActive\"");

            table.HasCheckConstraint(
                "ck_sms_templates_deleted_at",
                "\"IsDeleted\" = (\"DeletedAt\" IS NOT NULL)");
        });
    }
}