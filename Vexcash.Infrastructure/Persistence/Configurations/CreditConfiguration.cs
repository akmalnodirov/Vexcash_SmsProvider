using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Vexcash.Domain.CreditManagement;

namespace Vexcash.Infrastructure.Persistence.Configurations;

public sealed class CreditConfiguration : IEntityTypeConfiguration<Credit>
{
    public void Configure(EntityTypeBuilder<Credit> builder)
    {
        builder.HasKey(credit => credit.Id);

        builder
            .HasOne<Customer>()
            .WithMany()
            .HasForeignKey(credit => credit.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasAlternateKey(credit => new { credit.Id, credit.CustomerId });

        builder.OwnsOne(credit => credit.CreditNumber, creditNumber =>
        {
            creditNumber
                .Property(number => number.Value)
                .IsRequired()
                .HasMaxLength(100);

            creditNumber
                .HasIndex(number => number.Value)
                .IsUnique();

            creditNumber.Property<uint>("xmin")
                .IsRowVersion();
        });

        builder
            .Navigation(credit => credit.CreditNumber)
            .IsRequired();

        // A credit's amount and currency form one Money value in the domain.
        // ComplexProperty lets EF save them in separate columns on the credit row
        // and read them back as a single Money value without a separate table or key.
        builder.ComplexProperty(credit => credit.Amount, money =>
        {
            money.IsRequired();

            money
                .Property(value => value.Amount)
                .HasPrecision(18, 2);

            money
                .Property(value => value.Currency)
                .IsRequired()
                .HasMaxLength(3);
        });

        builder.Property(credit => credit.DueDate)
            .HasColumnType("date");

        builder.HasIndex(credit => new { credit.CustomerId, credit.DueDate });

        builder.Property(credit => credit.IsDeleted)
            .HasDefaultValue(false);

        builder.HasQueryFilter(credit => !credit.IsDeleted);

        builder.Property<uint>("xmin")
            .IsRowVersion();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint(
                "CK_Credit_PositiveAmount",
                """
                "Amount_Amount" > 0
                """);

            table.HasCheckConstraint(
                "CK_Credit_EuroCurrency",
                """
                "Amount_Currency" = 'EUR'
                """);

            table.HasCheckConstraint(
                "CK_Credit_DeletionState",
                """
                "IsDeleted" = ("DeletedAt" IS NOT NULL)
                """);
        });
    }
}