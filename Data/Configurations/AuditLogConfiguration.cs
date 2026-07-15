using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");

        builder.HasKey(auditLog => auditLog.Id);

        builder.Property(auditLog => auditLog.UserId)
            .HasMaxLength(450);

        builder.Property(auditLog => auditLog.Action)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(auditLog => auditLog.EntityType)
            .HasMaxLength(100);

        builder.Property(auditLog => auditLog.EntityId)
            .HasMaxLength(450);

        builder.Property(auditLog => auditLog.Details)
            .HasMaxLength(2000);

        builder.Property(auditLog => auditLog.IpAddress)
            .HasMaxLength(45);

        builder.HasIndex(auditLog => auditLog.CreatedAt)
            .HasDatabaseName("IX_AuditLogs_CreatedAt");

        builder.HasIndex(auditLog => new { auditLog.UserId, auditLog.Action })
            .HasDatabaseName("IX_AuditLogs_UserId_Action");
    }
}
