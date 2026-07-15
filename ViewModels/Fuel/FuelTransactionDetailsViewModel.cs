namespace TransportLogisticsManagement.ViewModels.Fuel;

public sealed class FuelTransactionDetailsViewModel
{
    public int Id { get; init; }
    public required string VehicleDisplayName { get; init; }
    public required string DriverDisplayName { get; init; }
    public decimal Liters { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TotalAmount { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
