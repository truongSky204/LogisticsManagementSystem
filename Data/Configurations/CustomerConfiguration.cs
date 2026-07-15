using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.CustomerCode)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(customer => customer.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(customer => customer.ContactPerson)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(customer => customer.PhoneNumber)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(customer => customer.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(customer => customer.Address)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(customer => customer.CustomerType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(customer => customer.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(customer => customer.CreatedBy)
            .HasMaxLength(450);

        builder.Property(customer => customer.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(customer => customer.CustomerCode)
            .IsUnique()
            .HasDatabaseName("UX_Customers_CustomerCode");

        builder.HasIndex(customer => new { customer.CustomerType, customer.Status })
            .HasDatabaseName("IX_Customers_CustomerType_Status");

        builder.HasQueryFilter(customer => !customer.IsDeleted);
    }
}
