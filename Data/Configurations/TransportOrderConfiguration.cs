using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class TransportOrderConfiguration
    : IEntityTypeConfiguration<TransportOrder>
{
    public void Configure(EntityTypeBuilder<TransportOrder> builder)
    {
        builder.ToTable(
            "TransportOrders",
            tableBuilder => tableBuilder.HasCheckConstraint(
                "CK_TransportOrders_DifferentLocations",
                "[PickupLocation] <> [DeliveryLocation]"));

        builder.HasKey(order => order.Id);

        builder.Property(order => order.OrderCode)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(order => order.PickupLocation)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(order => order.DeliveryLocation)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(order => order.ExpectedDeliveryDate)
            .HasColumnType("date");

        builder.Property(order => order.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(order => order.PaymentStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(order => order.CreatedBy)
            .HasMaxLength(450);

        builder.Property(order => order.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(order => order.OrderCode)
            .IsUnique()
            .HasDatabaseName("UX_TransportOrders_OrderCode");

        builder.HasIndex(order => new
        {
            order.Status,
            order.PaymentStatus,
            order.CreatedAt
        })
            .HasDatabaseName("IX_TransportOrders_Status_PaymentStatus_CreatedAt");

        builder.HasIndex(order => order.CustomerId)
            .HasDatabaseName("IX_TransportOrders_CustomerId");

        builder.HasIndex(order => order.VehicleId)
            .HasDatabaseName("IX_TransportOrders_VehicleId");

        builder.HasIndex(order => order.DriverId)
            .HasDatabaseName("IX_TransportOrders_DriverId");

        builder.HasOne(order => order.Customer)
            .WithMany()
            .HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(order => order.Vehicle)
            .WithMany()
            .HasForeignKey(order => order.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(order => order.Driver)
            .WithMany()
            .HasForeignKey(order => order.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(order => !order.IsDeleted);
    }
}
