using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.TransportOrders;

public sealed class TransportOrderDetailsViewModel
{
    public int Id { get; init; }
    public required string OrderCode { get; init; }
    public required string CustomerCode { get; init; }
    public required string CustomerName { get; init; }
    public required string PickupLocation { get; init; }
    public required string DeliveryLocation { get; init; }
    public required string VehicleDisplayName { get; init; }
    public required string DriverDisplayName { get; init; }
    public DateTime ExpectedDeliveryDate { get; init; }
    public TransportOrderStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public PaymentStatus PaymentStatus { get; init; }
    public required string PaymentStatusDisplayName { get; init; }
    public required string PaymentStatusCssClass { get; init; }
    public IReadOnlyList<TransportOrderTimelineItemViewModel> Timeline { get; init; } = [];
    public bool CanCancel { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}

public sealed class TransportOrderTimelineItemViewModel
{
    public required string DisplayName { get; init; }
    public required string IconCssClass { get; init; }
    public bool IsCompleted { get; init; }
    public bool IsCurrent { get; init; }
}
