using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Maintenance;

public sealed class MaintenanceDetailsViewModel
{
    public int Id { get; init; }
    public int VehicleId { get; init; }
    public required string VehicleCode { get; init; }
    public required string LicensePlate { get; init; }
    public required string MaintenanceType { get; init; }
    public DateTime MaintenanceDate { get; init; }
    public decimal Cost { get; init; }
    public MaintenanceStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
