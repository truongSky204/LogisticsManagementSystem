using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Customers;

public sealed class CustomerIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public string? CustomerType { get; set; }
    public string SortBy { get; set; } = "customerCode";
    public string SortDirection { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class CustomerIndexViewModel
{
    public IReadOnlyList<CustomerListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<string> CustomerTypes { get; init; } = [];
    public string? SearchTerm { get; init; }
    public string? CustomerType { get; init; }
    public string SortBy { get; init; } = "customerCode";
    public string SortDirection { get; init; } = "asc";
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

public sealed class CustomerListItemViewModel
{
    public int Id { get; init; }
    public required string CustomerCode { get; init; }
    public required string Name { get; init; }
    public required string ContactPerson { get; init; }
    public required string PhoneNumber { get; init; }
    public required string Email { get; init; }
    public required string Address { get; init; }
    public required string CustomerType { get; init; }
    public CustomerStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
}
