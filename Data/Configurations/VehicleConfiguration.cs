using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("Vehicles", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_Vehicles_LoadCapacity_Positive",
                "[LoadCapacity] > 0");
            tableBuilder.HasCheckConstraint(
                "CK_Vehicles_RegistrationDates",
                "[RegistrationDate] <= [RegistrationExpiryDate]");
        });

        builder.HasKey(vehicle => vehicle.Id);

        builder.Property(vehicle => vehicle.VehicleCode)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(vehicle => vehicle.LicensePlate)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(vehicle => vehicle.NormalizedLicensePlate)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(vehicle => vehicle.Brand)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(vehicle => vehicle.LoadCapacity)
            .HasPrecision(18, 2);

        builder.Property(vehicle => vehicle.Color)
            .HasMaxLength(50);

        builder.Property(vehicle => vehicle.RegistrationDate)
            .HasColumnType("date");

        builder.Property(vehicle => vehicle.RegistrationExpiryDate)
            .HasColumnType("date");

        builder.Property(vehicle => vehicle.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(vehicle => vehicle.Notes)
            .HasMaxLength(1000);

        builder.Property(vehicle => vehicle.CreatedBy)
            .HasMaxLength(100);

        builder.Property(vehicle => vehicle.UpdatedBy)
            .HasMaxLength(100);

        builder.HasIndex(vehicle => vehicle.VehicleCode)
            .IsUnique()
            .HasDatabaseName("UX_Vehicles_VehicleCode");

        builder.HasIndex(vehicle => vehicle.NormalizedLicensePlate)
            .IsUnique()
            .HasDatabaseName("UX_Vehicles_NormalizedLicensePlate");

        builder.HasIndex(vehicle => new { vehicle.VehicleTypeId, vehicle.Status })
            .HasDatabaseName("IX_Vehicles_VehicleTypeId_Status");

        builder.HasOne(vehicle => vehicle.VehicleType)
            .WithMany(vehicleType => vehicleType.Vehicles)
            .HasForeignKey(vehicle => vehicle.VehicleTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(vehicle => !vehicle.IsDeleted);
    }
}
