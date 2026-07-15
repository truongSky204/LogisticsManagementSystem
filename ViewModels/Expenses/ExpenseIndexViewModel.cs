using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Expenses;

public sealed class ExpenseIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public ExpenseType? ExpenseType { get; set; }
    public int? VehicleId { get; set; }
    public int? TripId { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }

    public string SortBy { get; set; } = "createdAt";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class ExpenseIndexViewModel
{
    public IReadOnlyList<ExpenseListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<ExpenseTypeOptionViewModel> ExpenseTypes { get; init; } = [];
    public IReadOnlyList<ExpenseReferenceOptionViewModel> Vehicles { get; init; } = [];
    public IReadOnlyList<ExpenseTripOptionViewModel> Trips { get; init; } = [];
    public string? SearchTerm { get; init; }
    public ExpenseType? ExpenseType { get; init; }
    public int? VehicleId { get; init; }
    public int? TripId { get; init; }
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

public sealed class ExpenseListItemViewModel
{
    public int Id { get; init; }
    public ExpenseType ExpenseType { get; init; }
    public required string ExpenseTypeDisplayName { get; init; }
    public required string ExpenseTypeCssClass { get; init; }
    public string? TripCode { get; init; }
    public required string VehicleDisplayName { get; init; }
    public decimal Amount { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
