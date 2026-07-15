using TransportLogisticsManagement.ViewModels.Warehouses;

namespace TransportLogisticsManagement.Services.Warehouses;

public interface IWarehouseService
{
    Task<WarehouseIndexViewModel> GetIndexAsync(
        WarehouseIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    WarehouseFormViewModel GetCreateViewModel();

    Task<WarehouseFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<WarehouseDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<WarehouseOperationResult> CreateAsync(
        WarehouseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<WarehouseOperationResult> UpdateAsync(
        WarehouseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<WarehouseOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class WarehouseOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static WarehouseOperationResult Success() =>
        new() { Succeeded = true };

    public static WarehouseOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static WarehouseOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };
}
