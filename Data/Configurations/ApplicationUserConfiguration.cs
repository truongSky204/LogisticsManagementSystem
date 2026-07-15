using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class ApplicationUserConfiguration
    : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.FullName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(user => user.IsActive)
            .HasDefaultValue(true);

        builder.Property(user => user.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(user => user.CreatedBy)
            .HasMaxLength(450);

        builder.Property(user => user.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL")
            .HasDatabaseName("UX_Users_NormalizedEmail");

        builder.HasIndex(user => new { user.IsDeleted, user.IsActive })
            .HasDatabaseName("IX_Users_IsDeleted_IsActive");

        builder.HasMany(user => user.AuditLogs)
            .WithOne(auditLog => auditLog.User)
            .HasForeignKey(auditLog => auditLog.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(user => !user.IsDeleted);
    }
}
