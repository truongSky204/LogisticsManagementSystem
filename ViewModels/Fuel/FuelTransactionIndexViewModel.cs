using System.ComponentModel.DataAnnotations;

namespace TransportLogisticsManagement.ViewModels.Fuel;

public sealed class FuelTransactionIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public int? VehicleId { get; set; }
    public int? DriverId { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class FuelTransactionIndexViewModel
{
    public IReadOnlyList<FuelTransactionListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<FuelReferenceOptionViewModel> Vehicles { get; init; } = [];
    public IReadOnlyList<FuelReferenceOptionViewModel> Drivers { get; init; } = [];
    public string? SearchTerm { get; init; }
    public int? VehicleId { get; init; }
    public int? DriverId { get; init; }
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

public sealed class FuelTransactionListItemViewModel
{
    public int Id { get; init; }
    public required string VehicleDisplayName { get; init; }
    public required string DriverDisplayName { get; init; }
    public decimal Liters { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TotalAmount { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
