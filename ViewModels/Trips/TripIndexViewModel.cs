using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Trips;

public sealed class TripIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public TripStatus? Status { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class TripIndexViewModel
{
    public IReadOnlyList<TripListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<TripStatusOptionViewModel> Statuses { get; init; } = [];
    public string? SearchTerm { get; init; }
    public TripStatus? Status { get; init; }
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

public sealed class TripListItemViewModel
{
    public int Id { get; init; }
    public required string TripCode { get; init; }
    public required string OrderCode { get; init; }
    public required string CustomerName { get; init; }
    public required string VehicleDisplayName { get; init; }
    public required string DriverDisplayName { get; init; }
    public required string RouteDisplayName { get; init; }
    public TripStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? StartedAt { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
    public bool CanStart { get; init; }
    public bool CanComplete { get; init; }
    public bool CanCancel { get; init; }
}

public sealed class TripStatusOptionViewModel
{
    public TripStatus Value { get; init; }
    public required string DisplayName { get; init; }
}
