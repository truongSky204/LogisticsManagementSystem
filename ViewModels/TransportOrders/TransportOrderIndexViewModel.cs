using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.TransportOrders;

public sealed class TransportOrderIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public TransportOrderStatus? Status { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class TransportOrderIndexViewModel
{
    public IReadOnlyList<TransportOrderListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<TransportOrderStatusOptionViewModel> Statuses { get; init; } = [];
    public IReadOnlyList<PaymentStatusOptionViewModel> PaymentStatuses { get; init; } = [];
    public string? SearchTerm { get; init; }
    public TransportOrderStatus? Status { get; init; }
    public PaymentStatus? PaymentStatus { get; init; }
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public string? DateRangeError { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public string SortDirection { get; init; } = "desc";
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalItems { get; init; }
    public int TotalPages { get; init; }
    public int FirstItemNumber => TotalItems == 0
        ? 0
        : (int)Math.Min(((long)Page - 1) * PageSize + 1, TotalItems);
    public int LastItemNumber => TotalItems == 0
        ? 0
        : (int)Math.Min((long)Page * PageSize, TotalItems);
}

public sealed class TransportOrderListItemViewModel
{
    public int Id { get; init; }
    public required string OrderCode { get; init; }
    public required string CustomerName { get; init; }
    public required string PickupLocation { get; init; }
    public required string DeliveryLocation { get; init; }
    public required string VehicleDisplayName { get; init; }
    public required string DriverDisplayName { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTime ExpectedDeliveryDate { get; init; }
    public TransportOrderStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public PaymentStatus PaymentStatus { get; init; }
    public required string PaymentStatusDisplayName { get; init; }
    public required string PaymentStatusCssClass { get; init; }
    public bool CanCancel { get; init; }
}
