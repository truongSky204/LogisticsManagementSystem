using TransportLogisticsManagement.ViewModels.Fuel;

namespace TransportLogisticsManagement.Services.Fuel;

public interface IFuelTransactionService
{
    Task<FuelTransactionIndexViewModel> GetIndexAsync(
        FuelTransactionIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<FuelTransactionFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<FuelTransactionFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<FuelTransactionDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<bool> PopulateFormOptionsAsync(
        FuelTransactionFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default);

    Task<FuelTransactionOperationResult> CreateAsync(
        FuelTransactionFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<FuelTransactionOperationResult> UpdateAsync(
        FuelTransactionFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<FuelTransactionOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class FuelTransactionOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static FuelTransactionOperationResult Success() =>
        new() { Succeeded = true };

    public static FuelTransactionOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static FuelTransactionOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };
}
