using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class TransportRouteConfiguration
    : IEntityTypeConfiguration<TransportRoute>
{
    public void Configure(EntityTypeBuilder<TransportRoute> builder)
    {
        builder.ToTable("Routes", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_Routes_DifferentLocations",
                "[Origin] <> [Destination]");
            tableBuilder.HasCheckConstraint(
                "CK_Routes_Distance_Positive",
                "[DistanceKilometers] > 0");
            tableBuilder.HasCheckConstraint(
                "CK_Routes_Duration_Positive",
                "[EstimatedDurationMinutes] > 0");
            tableBuilder.HasCheckConstraint(
                "CK_Routes_Cost_NonNegative",
                "[EstimatedCost] >= 0");
        });

        builder.HasKey(route => route.Id);

        builder.Property(route => route.Origin)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(route => route.Destination)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(route => route.DistanceKilometers)
            .HasPrecision(18, 2);

        builder.Property(route => route.EstimatedCost)
            .HasPrecision(18, 2);

        builder.Property(route => route.CreatedBy)
            .HasMaxLength(450);

        builder.Property(route => route.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(route => new { route.Origin, route.Destination })
            .HasDatabaseName("IX_Routes_Origin_Destination");

        builder.HasQueryFilter(route => !route.IsDeleted);
    }
}
