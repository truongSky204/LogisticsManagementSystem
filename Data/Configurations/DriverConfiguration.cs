using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.ToTable("Drivers", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_Drivers_LicenseDates",
                "[LicenseIssueDate] <= [LicenseExpiryDate]");
        });

        builder.HasKey(driver => driver.Id);

        builder.Property(driver => driver.DriverCode)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(driver => driver.FullName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(driver => driver.DateOfBirth)
            .HasColumnType("date");

        builder.Property(driver => driver.Gender)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(driver => driver.CitizenIdentificationNumber)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(driver => driver.Address)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(driver => driver.PhoneNumber)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(driver => driver.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(driver => driver.DrivingLicenseNumber)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(driver => driver.NormalizedDrivingLicenseNumber)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(driver => driver.LicenseClass)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(driver => driver.LicenseIssueDate)
            .HasColumnType("date");

        builder.Property(driver => driver.LicenseExpiryDate)
            .HasColumnType("date");

        builder.Property(driver => driver.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(driver => driver.CreatedBy)
            .HasMaxLength(450);

        builder.Property(driver => driver.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(driver => driver.DriverCode)
            .IsUnique()
            .HasDatabaseName("UX_Drivers_DriverCode");

        builder.HasIndex(driver => driver.NormalizedDrivingLicenseNumber)
            .IsUnique()
            .HasDatabaseName("UX_Drivers_NormalizedDrivingLicenseNumber");

        builder.HasIndex(driver => new { driver.Status, driver.LicenseClass })
            .HasDatabaseName("IX_Drivers_Status_LicenseClass");

        builder.HasQueryFilter(driver => !driver.IsDeleted);
    }
}
