using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Maintenance;

public sealed class MaintenanceIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public int? VehicleId { get; set; }
    public MaintenanceStatus? Status { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }

    public string SortBy { get; set; } = "maintenanceDate";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class MaintenanceIndexViewModel
{
    public IReadOnlyList<MaintenanceListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<MaintenanceReferenceOptionViewModel> Vehicles { get; init; } = [];
    public IReadOnlyList<MaintenanceStatusOptionViewModel> Statuses { get; init; } = [];
    public string? SearchTerm { get; init; }
    public int? VehicleId { get; init; }
    public MaintenanceStatus? Status { get; init; }
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public string? DateRangeError { get; init; }
    public string SortBy { get; init; } = "maintenanceDate";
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

public sealed class MaintenanceListItemViewModel
{
    public int Id { get; init; }
    public required string VehicleDisplayName { get; init; }
    public required string MaintenanceType { get; init; }
    public DateTime MaintenanceDate { get; init; }
    public decimal Cost { get; init; }
    public MaintenanceStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
}
