namespace TransportLogisticsManagement.ViewModels.Routes;

public sealed class TransportRouteIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public string SortBy { get; set; } = "origin";
    public string SortDirection { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class TransportRouteIndexViewModel
{
    public IReadOnlyList<TransportRouteListItemViewModel> Items { get; init; } = [];
    public string? SearchTerm { get; init; }
    public string SortBy { get; init; } = "origin";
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

public sealed class TransportRouteListItemViewModel
{
    public int Id { get; init; }
    public required string Origin { get; init; }
    public required string Destination { get; init; }
    public decimal DistanceKilometers { get; init; }
    public int EstimatedDurationMinutes { get; init; }
    public required string EstimatedDurationDisplay { get; init; }
    public decimal EstimatedCost { get; init; }
}
