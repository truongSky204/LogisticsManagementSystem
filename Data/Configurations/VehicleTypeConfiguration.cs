using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class VehicleTypeConfiguration : IEntityTypeConfiguration<VehicleType>
{
    private static readonly DateTimeOffset SeedCreatedAt =
        new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<VehicleType> builder)
    {
        builder.ToTable("VehicleTypes");

        builder.HasKey(vehicleType => vehicleType.Id);

        builder.Property(vehicleType => vehicleType.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(vehicleType => vehicleType.Description)
            .HasMaxLength(500);

        builder.Property(vehicleType => vehicleType.CreatedBy)
            .HasMaxLength(100);

        builder.Property(vehicleType => vehicleType.UpdatedBy)
            .HasMaxLength(100);

        builder.HasIndex(vehicleType => vehicleType.Name)
            .IsUnique()
            .HasDatabaseName("UX_VehicleTypes_Name");

        builder.HasQueryFilter(vehicleType => !vehicleType.IsDeleted);

        builder.HasData(
            new
            {
                Id = 1,
                Name = "Xe tải thùng",
                Description = "Xe tải thùng kín hoặc thùng bạt",
                CreatedAt = SeedCreatedAt,
                IsDeleted = false
            },
            new
            {
                Id = 2,
                Name = "Xe tải lạnh",
                Description = "Xe vận chuyển hàng cần bảo quản lạnh",
                CreatedAt = SeedCreatedAt,
                IsDeleted = false
            },
            new
            {
                Id = 3,
                Name = "Xe đầu kéo",
                Description = "Xe đầu kéo rơ-moóc hoặc sơ-mi rơ-moóc",
                CreatedAt = SeedCreatedAt,
                IsDeleted = false
            },
            new
            {
                Id = 4,
                Name = "Xe bán tải",
                Description = "Xe bán tải phục vụ vận chuyển nhẹ",
                CreatedAt = SeedCreatedAt,
                IsDeleted = false
            },
            new
            {
                Id = 5,
                Name = "Xe container",
                Description = "Xe vận chuyển container",
                CreatedAt = SeedCreatedAt,
                IsDeleted = false
            });
    }
}
