using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Vehicles;

public sealed class VehicleIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public int? VehicleTypeId { get; set; }
    public VehicleStatus? Status { get; set; }
    public string SortBy { get; set; } = "vehicleCode";
    public string SortDirection { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class VehicleIndexViewModel
{
    public IReadOnlyList<VehicleListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<VehicleTypeOptionViewModel> VehicleTypes { get; init; } = [];
    public IReadOnlyList<VehicleStatusOptionViewModel> Statuses { get; init; } = [];
    public string? SearchTerm { get; init; }
    public int? VehicleTypeId { get; init; }
    public VehicleStatus? Status { get; init; }
    public string SortBy { get; init; } = "vehicleCode";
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

public sealed class VehicleListItemViewModel
{
    public int Id { get; init; }
    public required string VehicleCode { get; init; }
    public required string LicensePlate { get; init; }
    public required string VehicleTypeName { get; init; }
    public required string Brand { get; init; }
    public int ManufactureYear { get; init; }
    public decimal LoadCapacity { get; init; }
    public required string ResponsibleDriverName { get; init; }
    public DateTime RegistrationDate { get; init; }
    public DateTime RegistrationExpiryDate { get; init; }
    public required string RegistrationExpiryCssClass { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
}
