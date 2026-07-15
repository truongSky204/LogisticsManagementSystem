using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Drivers;

public sealed class DriverIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public DriverStatus? Status { get; set; }
    public string? LicenseClass { get; set; }
    public string SortBy { get; set; } = "driverCode";
    public string SortDirection { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class DriverIndexViewModel
{
    public IReadOnlyList<DriverListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<DriverStatusOptionViewModel> Statuses { get; init; } = [];
    public IReadOnlyList<string> LicenseClasses { get; init; } = [];
    public string? SearchTerm { get; init; }
    public DriverStatus? Status { get; init; }
    public string? LicenseClass { get; init; }
    public string SortBy { get; init; } = "driverCode";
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

public sealed class DriverListItemViewModel
{
    public int Id { get; init; }
    public required string DriverCode { get; init; }
    public required string FullName { get; init; }
    public required string PhoneNumber { get; init; }
    public required string Email { get; init; }
    public required string DrivingLicenseNumber { get; init; }
    public required string LicenseClass { get; init; }
    public DateTime LicenseExpiryDate { get; init; }
    public required string AssignedVehicleDisplayName { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public required string LicenseExpiryCssClass { get; init; }
}
