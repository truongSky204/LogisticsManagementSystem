using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable(
            "Warehouses",
            tableBuilder => tableBuilder.HasCheckConstraint(
                "CK_Warehouses_Capacity_Positive",
                "[Capacity] > 0"));

        builder.HasKey(warehouse => warehouse.Id);

        builder.Property(warehouse => warehouse.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(warehouse => warehouse.Address)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(warehouse => warehouse.Capacity)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(warehouse => warehouse.ManagerName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(warehouse => warehouse.CreatedBy)
            .HasMaxLength(450);

        builder.Property(warehouse => warehouse.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(warehouse => warehouse.Name)
            .HasDatabaseName("IX_Warehouses_Name");

        builder.HasQueryFilter(warehouse => !warehouse.IsDeleted);
    }
}
