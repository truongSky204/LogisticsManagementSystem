using TransportLogisticsManagement.ViewModels.Vehicles;

namespace TransportLogisticsManagement.Services.Vehicles;

public interface IVehicleService
{
    Task<VehicleIndexViewModel> GetIndexAsync(
        VehicleIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<VehicleFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<VehicleFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<VehicleDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task PopulateFormOptionsAsync(
        VehicleFormViewModel viewModel,
        CancellationToken cancellationToken = default);

    Task<VehicleOperationResult> CreateAsync(
        VehicleFormViewModel viewModel,
        string actor,
        CancellationToken cancellationToken = default);

    Task<VehicleOperationResult> UpdateAsync(
        VehicleFormViewModel viewModel,
        string actor,
        CancellationToken cancellationToken = default);

    Task<VehicleOperationResult> SoftDeleteAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default);
}

public sealed class VehicleOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static VehicleOperationResult Success() => new() { Succeeded = true };

    public static VehicleOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static VehicleOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };

    public static VehicleOperationResult Failure(string key, string message) =>
        Failure(new Dictionary<string, string> { [key] = message });
}
