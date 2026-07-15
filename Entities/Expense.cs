using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.Entities;

public sealed class Expense
{
    public int Id { get; set; }
    public ExpenseType ExpenseType { get; set; }
    public int? TripId { get; set; }
    public Trip? Trip { get; set; }
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
