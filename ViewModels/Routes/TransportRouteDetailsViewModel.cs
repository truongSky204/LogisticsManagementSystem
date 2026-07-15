namespace TransportLogisticsManagement.ViewModels.Routes;

public sealed class TransportRouteDetailsViewModel
{
    public int Id { get; init; }
    public required string Origin { get; init; }
    public required string Destination { get; init; }
    public decimal DistanceKilometers { get; init; }
    public int EstimatedDurationMinutes { get; init; }
    public required string EstimatedDurationDisplay { get; init; }
    public decimal EstimatedCost { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
