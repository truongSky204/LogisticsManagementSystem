namespace TransportLogisticsManagement.ViewModels.Warehouses;

public sealed class WarehouseDetailsViewModel
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required string Address { get; init; }
    public decimal Capacity { get; init; }
    public required string ManagerName { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
