using TransportLogisticsManagement.ViewModels.Maintenance;

namespace TransportLogisticsManagement.Services.Maintenance;

public interface IMaintenanceService
{
    Task<MaintenanceIndexViewModel> GetIndexAsync(
        MaintenanceIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<MaintenanceFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<MaintenanceFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<MaintenanceDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<bool> PopulateFormOptionsAsync(
        MaintenanceFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default);

    Task<MaintenanceOperationResult> CreateAsync(
        MaintenanceFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<MaintenanceOperationResult> UpdateAsync(
        MaintenanceFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<MaintenanceOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class MaintenanceOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static MaintenanceOperationResult Success() =>
        new() { Succeeded = true };

    public static MaintenanceOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static MaintenanceOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };
}
