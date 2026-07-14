using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.Entities;

public sealed class Vehicle
{
    public int Id { get; set; }
    public string VehicleCode { get; set; } = string.Empty;
    public string LicensePlate { get; set; } = string.Empty;
    public string NormalizedLicensePlate { get; set; } = string.Empty;
    public int VehicleTypeId { get; set; }
    public VehicleType VehicleType { get; set; } = null!;
    public string Brand { get; set; } = string.Empty;
    public int ManufactureYear { get; set; }
    public decimal LoadCapacity { get; set; }
    public string? Color { get; set; }
    public DateTime RegistrationDate { get; set; }
    public DateTime RegistrationExpiryDate { get; set; }
    public VehicleStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
