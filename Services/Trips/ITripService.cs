using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.ViewModels.Trips;

namespace TransportLogisticsManagement.Services.Trips;

public interface ITripService
{
    Task<TripIndexViewModel> GetIndexAsync(
        TripIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<TripFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task PopulateFormOptionsAsync(
        TripFormViewModel viewModel,
        CancellationToken cancellationToken = default);

    Task<TripDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<TripOperationResult> CreateAsync(
        TripFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<TripOperationResult> UpdateStatusAsync(
        int id,
        TripStatus requestedStatus,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class TripOperationResult
{
    private TripOperationResult(
        bool succeeded,
        bool isNotFound,
        IReadOnlyDictionary<string, string>? errors = null)
    {
        Succeeded = succeeded;
        IsNotFound = isNotFound;
        Errors = errors ?? new Dictionary<string, string>();
    }

    public bool Succeeded { get; }
    public bool IsNotFound { get; }
    public IReadOnlyDictionary<string, string> Errors { get; }

    public static TripOperationResult Success() => new(true, false);
    public static TripOperationResult NotFound() => new(false, true);

    public static TripOperationResult Failure(
        string key,
        string message) => new(
            false,
            false,
            new Dictionary<string, string> { [key] = message });

    public static TripOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) => new(false, false, errors);
}
