namespace TransportLogisticsManagement.ViewModels.Vehicles;

public sealed class VehicleDetailsViewModel
{
    public int Id { get; init; }
    public required string VehicleCode { get; init; }
    public required string LicensePlate { get; init; }
    public required string VehicleTypeName { get; init; }
    public required string Brand { get; init; }
    public int ManufactureYear { get; init; }
    public decimal LoadCapacity { get; init; }
    public string? Color { get; init; }
    public required string ResponsibleDriverName { get; init; }
    public DateTime RegistrationDate { get; init; }
    public DateTime RegistrationExpiryDate { get; init; }
    public required string RegistrationExpiryCssClass { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public required string CreatedBy { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? UpdatedBy { get; init; }
}
