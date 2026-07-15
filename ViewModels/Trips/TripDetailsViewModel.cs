using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Trips;

public sealed class TripDetailsViewModel
{
    public int Id { get; init; }
    public required string TripCode { get; init; }
    public required string OrderCode { get; init; }
    public required string CustomerName { get; init; }
    public required string PickupLocation { get; init; }
    public required string DeliveryLocation { get; init; }
    public required string VehicleDisplayName { get; init; }
    public required string DriverDisplayName { get; init; }
    public required string RouteDisplayName { get; init; }
    public decimal RouteDistanceKilometers { get; init; }
    public int EstimatedDurationMinutes { get; init; }
    public TripStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? StartedAt { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
    public bool CanStart { get; init; }
    public bool CanComplete { get; init; }
    public bool CanCancel { get; init; }
    public IReadOnlyList<TripTimelineItemViewModel> Timeline { get; init; } = [];
}

public sealed class TripTimelineItemViewModel
{
    public required string DisplayName { get; init; }
    public required string IconCssClass { get; init; }
    public bool IsCompleted { get; init; }
    public bool IsCurrent { get; init; }
}
