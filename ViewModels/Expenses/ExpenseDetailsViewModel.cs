using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Expenses;

public sealed class ExpenseDetailsViewModel
{
    public int Id { get; init; }
    public ExpenseType ExpenseType { get; init; }
    public required string ExpenseTypeDisplayName { get; init; }
    public required string ExpenseTypeCssClass { get; init; }
    public string? TripCode { get; init; }
    public required string VehicleDisplayName { get; init; }
    public decimal Amount { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
