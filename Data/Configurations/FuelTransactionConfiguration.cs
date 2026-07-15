using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class FuelTransactionConfiguration
    : IEntityTypeConfiguration<FuelTransaction>
{
    public void Configure(EntityTypeBuilder<FuelTransaction> builder)
    {
        builder.ToTable(
            "FuelTransactions",
            tableBuilder =>
            {
                tableBuilder.HasCheckConstraint(
                    "CK_FuelTransactions_Liters_Positive",
                    "[Liters] > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_FuelTransactions_UnitPrice_Positive",
                    "[UnitPrice] > 0");
                tableBuilder.HasCheckConstraint(
                    "CK_FuelTransactions_TotalAmount_Positive",
                    "[TotalAmount] > 0");
            });

        builder.HasKey(transaction => transaction.Id);

        builder.Property(transaction => transaction.Liters)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(transaction => transaction.UnitPrice)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(transaction => transaction.TotalAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(transaction => transaction.CreatedBy)
            .HasMaxLength(450);

        builder.Property(transaction => transaction.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(transaction => new
        {
            transaction.VehicleId,
            transaction.CreatedAt
        })
            .HasDatabaseName("IX_FuelTransactions_VehicleId_CreatedAt");

        builder.HasIndex(transaction => new
        {
            transaction.DriverId,
            transaction.CreatedAt
        })
            .HasDatabaseName("IX_FuelTransactions_DriverId_CreatedAt");

        builder.HasOne(transaction => transaction.Vehicle)
            .WithMany()
            .HasForeignKey(transaction => transaction.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.Driver)
            .WithMany()
            .HasForeignKey(transaction => transaction.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(transaction => !transaction.IsDeleted);
    }
}
