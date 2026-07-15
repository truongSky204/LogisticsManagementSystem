namespace TransportLogisticsManagement.ViewModels.Warehouses;

public sealed class WarehouseIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public string SortBy { get; set; } = "name";
    public string SortDirection { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class WarehouseIndexViewModel
{
    public IReadOnlyList<WarehouseListItemViewModel> Items { get; init; } = [];
    public string? SearchTerm { get; init; }
    public string SortBy { get; init; } = "name";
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

public sealed class WarehouseListItemViewModel
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required string Address { get; init; }
    public decimal Capacity { get; init; }
    public required string ManagerName { get; init; }
}
