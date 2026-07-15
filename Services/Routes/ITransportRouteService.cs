using TransportLogisticsManagement.ViewModels.Routes;

namespace TransportLogisticsManagement.Services.Routes;

public interface ITransportRouteService
{
    Task<TransportRouteIndexViewModel> GetIndexAsync(
        TransportRouteIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    TransportRouteFormViewModel GetCreateViewModel();

    Task<TransportRouteFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<TransportRouteDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<TransportRouteOperationResult> CreateAsync(
        TransportRouteFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<TransportRouteOperationResult> UpdateAsync(
        TransportRouteFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<TransportRouteOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class TransportRouteOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static TransportRouteOperationResult Success() =>
        new() { Succeeded = true };

    public static TransportRouteOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static TransportRouteOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };

    public static TransportRouteOperationResult Failure(string key, string message) =>
        Failure(new Dictionary<string, string> { [key] = message });
}
