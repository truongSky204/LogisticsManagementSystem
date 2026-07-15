namespace TransportLogisticsManagement.ViewModels.Drivers;

public sealed class DriverDetailsViewModel
{
    public int Id { get; init; }
    public required string DriverCode { get; init; }
    public required string FullName { get; init; }
    public DateTime DateOfBirth { get; init; }
    public required string GenderDisplayName { get; init; }
    public required string CitizenIdentificationNumber { get; init; }
    public required string Address { get; init; }
    public required string PhoneNumber { get; init; }
    public required string Email { get; init; }
    public required string DrivingLicenseNumber { get; init; }
    public required string LicenseClass { get; init; }
    public DateTime LicenseIssueDate { get; init; }
    public DateTime LicenseExpiryDate { get; init; }
    public required string LicenseExpiryCssClass { get; init; }
    public required string AssignedVehicleDisplayName { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
