using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable(
            "Payments",
            tableBuilder => tableBuilder.HasCheckConstraint(
                "CK_Payments_Amount_Positive",
                "[Amount] > 0"));

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(payment => payment.PaymentDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(payment => payment.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(payment => payment.CreatedBy)
            .HasMaxLength(450);

        builder.Property(payment => payment.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(payment => payment.TransportOrderId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Payments_ActiveTransportOrder");

        builder.HasIndex(payment => new { payment.CustomerId, payment.PaymentDate })
            .HasDatabaseName("IX_Payments_CustomerId_PaymentDate");

        builder.HasIndex(payment => new { payment.Status, payment.PaymentDate })
            .HasDatabaseName("IX_Payments_Status_PaymentDate");

        builder.HasOne(payment => payment.TransportOrder)
            .WithMany()
            .HasForeignKey(payment => payment.TransportOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(payment => payment.Customer)
            .WithMany()
            .HasForeignKey(payment => payment.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(payment => !payment.IsDeleted);
    }
}
