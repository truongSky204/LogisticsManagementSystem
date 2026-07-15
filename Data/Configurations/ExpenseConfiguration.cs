using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TransportLogisticsManagement.Entities;

namespace TransportLogisticsManagement.Data.Configurations;

public sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable(
            "Expenses",
            tableBuilder => tableBuilder.HasCheckConstraint(
                "CK_Expenses_Amount_Positive",
                "[Amount] > 0"));

        builder.HasKey(expense => expense.Id);

        builder.Property(expense => expense.ExpenseType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(expense => expense.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(expense => expense.Notes)
            .HasMaxLength(1000);

        builder.Property(expense => expense.CreatedBy)
            .HasMaxLength(450);

        builder.Property(expense => expense.UpdatedBy)
            .HasMaxLength(450);

        builder.HasIndex(expense => new { expense.ExpenseType, expense.CreatedAt })
            .HasDatabaseName("IX_Expenses_ExpenseType_CreatedAt");

        builder.HasIndex(expense => new { expense.VehicleId, expense.CreatedAt })
            .HasDatabaseName("IX_Expenses_VehicleId_CreatedAt");

        builder.HasIndex(expense => expense.TripId)
            .HasDatabaseName("IX_Expenses_TripId");

        builder.HasOne(expense => expense.Trip)
            .WithMany()
            .HasForeignKey(expense => expense.TripId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(expense => expense.Vehicle)
            .WithMany()
            .HasForeignKey(expense => expense.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(expense => !expense.IsDeleted);
    }
}
