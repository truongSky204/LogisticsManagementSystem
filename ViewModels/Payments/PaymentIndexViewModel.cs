using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Payments;

public sealed class PaymentIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public int? CustomerId { get; set; }
    public PaymentStatus? Status { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }

    public string SortBy { get; set; } = "paymentDate";
    public string SortDirection { get; set; } = "desc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class PaymentIndexViewModel
{
    public IReadOnlyList<PaymentListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<PaymentReferenceOptionViewModel> Customers { get; init; } = [];
    public IReadOnlyList<PaymentStatusOptionViewModel> Statuses { get; init; } = [];
    public string? SearchTerm { get; init; }
    public int? CustomerId { get; init; }
    public PaymentStatus? Status { get; init; }
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public string? DateRangeError { get; init; }
    public string SortBy { get; init; } = "paymentDate";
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

public sealed class PaymentListItemViewModel
{
    public int Id { get; init; }
    public required string OrderCode { get; init; }
    public required string CustomerDisplayName { get; init; }
    public decimal Amount { get; init; }
    public DateTime PaymentDate { get; init; }
    public PaymentStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
}

public sealed class PaymentReferenceOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
}
