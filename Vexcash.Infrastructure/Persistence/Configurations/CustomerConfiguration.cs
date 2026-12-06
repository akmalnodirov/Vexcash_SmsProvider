using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vexcash.Domain.CreditManagement;

namespace Vexcash.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(customer => customer.Id);

        builder
            .Property(customer => customer.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.OwnsOne(customer => customer.PhoneNumber, phoneNumber =>
        {
            phoneNumber
                .Property(phone => phone.Value)
                .IsRequired()
                .HasMaxLength(16);

            phoneNumber
                .HasIndex(phone => phone.Value)
                .IsUnique();

            phoneNumber
                .Property<uint>("xmin")
                .IsRowVersion();
        });

        builder
            .Navigation(customer => customer.PhoneNumber)
            .IsRequired();

        builder
            .Property(customer => customer.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder
            .Property(customer => customer.DeletedAt)
            .IsRequired(false);

        builder.HasQueryFilter(customer => !customer.IsDeleted);

        builder
            .Property<uint>("xmin")
            .IsRowVersion();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Customer_DeletionState",
                """
                "IsDeleted" = ("DeletedAt" IS NOT NULL)
                """);
        });
    }
}