using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class TripConfiguration : IEntityTypeConfiguration<Trip>
{
    public void Configure(EntityTypeBuilder<Trip> builder)
    {
        builder.ToTable(
            "Trips",
            tableBuilder => tableBuilder.HasCheckConstraint(
                "CK_Trips_TimeRange",
                "[EndedAt] IS NULL OR ([StartedAt] IS NOT NULL AND [EndedAt] >= [StartedAt])"));

        builder.HasKey(trip => trip.Id);

        builder.Property(trip => trip.TripCode)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(trip => trip.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(trip => trip.CreatedBy)
            .HasMaxLength(450);

        builder.Property(trip => trip.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(trip => trip.TripCode)
            .IsUnique()
            .HasDatabaseName("UX_Trips_TripCode");

        builder.HasIndex(trip => trip.TransportOrderId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0 AND [Status] <> N'Cancelled'")
            .HasDatabaseName("UX_Trips_ActiveTransportOrder");

        builder.HasIndex(trip => trip.VehicleId)
            .IsUnique()
            .HasFilter(
                "[IsDeleted] = 0 AND [Status] <> N'Completed' AND [Status] <> N'Cancelled'")
            .HasDatabaseName("UX_Trips_ActiveVehicle");

        builder.HasIndex(trip => trip.DriverId)
            .IsUnique()
            .HasFilter(
                "[IsDeleted] = 0 AND [Status] <> N'Completed' AND [Status] <> N'Cancelled'")
            .HasDatabaseName("UX_Trips_ActiveDriver");

        builder.HasIndex(trip => trip.TransportRouteId)
            .HasDatabaseName("IX_Trips_TransportRouteId");

        builder.HasIndex(trip => new { trip.Status, trip.CreatedAt })
            .HasDatabaseName("IX_Trips_Status_CreatedAt");

        builder.HasOne(trip => trip.TransportOrder)
            .WithMany()
            .HasForeignKey(trip => trip.TransportOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(trip => trip.Vehicle)
            .WithMany()
            .HasForeignKey(trip => trip.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(trip => trip.Driver)
            .WithMany()
            .HasForeignKey(trip => trip.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(trip => trip.TransportRoute)
            .WithMany()
            .HasForeignKey(trip => trip.TransportRouteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(trip => !trip.IsDeleted);
    }
}
