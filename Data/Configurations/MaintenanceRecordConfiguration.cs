using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class MaintenanceRecordConfiguration
    : IEntityTypeConfiguration<MaintenanceRecord>
{
    public void Configure(EntityTypeBuilder<MaintenanceRecord> builder)
    {
        builder.ToTable(
            "MaintenanceRecords",
            tableBuilder => tableBuilder.HasCheckConstraint(
                "CK_MaintenanceRecords_Cost_NonNegative",
                "[Cost] >= 0"));

        builder.HasKey(record => record.Id);

        builder.Property(record => record.MaintenanceType)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(record => record.MaintenanceDate)
            .HasColumnType("date")
            .IsRequired();

        builder.Property(record => record.Cost)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(record => record.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(record => record.CreatedBy)
            .HasMaxLength(450);

        builder.Property(record => record.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(record => new { record.VehicleId, record.MaintenanceDate })
            .HasDatabaseName("IX_MaintenanceRecords_VehicleId_MaintenanceDate");

        builder.HasIndex(record => new { record.Status, record.MaintenanceDate })
            .HasDatabaseName("IX_MaintenanceRecords_Status_MaintenanceDate");

        builder.HasIndex(record => record.VehicleId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Status] = N'InProgress'")
            .HasDatabaseName("UX_MaintenanceRecords_ActiveVehicle");

        builder.HasOne(record => record.Vehicle)
            .WithMany()
            .HasForeignKey(record => record.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(record => !record.IsDeleted);
    }
}
