using TransportLogisticsManagement.ViewModels.Drivers;

namespace TransportLogisticsManagement.Services.Drivers;

public interface IDriverService
{
    Task<DriverIndexViewModel> GetIndexAsync(
        DriverIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<DriverFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<DriverFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<DriverDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task PopulateFormOptionsAsync(
        DriverFormViewModel viewModel,
        CancellationToken cancellationToken = default);

    Task<DriverOperationResult> CreateAsync(
        DriverFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<DriverOperationResult> UpdateAsync(
        DriverFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<DriverOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class DriverOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static DriverOperationResult Success() => new() { Succeeded = true };

    public static DriverOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static DriverOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };

    public static DriverOperationResult Failure(string key, string message) =>
        Failure(new Dictionary<string, string> { [key] = message });
}
