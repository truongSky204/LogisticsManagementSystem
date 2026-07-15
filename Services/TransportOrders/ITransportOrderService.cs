using TransportLogisticsManagement.ViewModels.TransportOrders;

namespace TransportLogisticsManagement.Services.TransportOrders;

public interface ITransportOrderService
{
    Task<TransportOrderIndexViewModel> GetIndexAsync(
        TransportOrderIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<TransportOrderFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<TransportOrderFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<TransportOrderDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<bool> PopulateFormOptionsAsync(
        TransportOrderFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default);

    Task<TransportOrderOperationResult> CreateAsync(
        TransportOrderFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<TransportOrderOperationResult> UpdateAsync(
        TransportOrderFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<TransportOrderOperationResult> CancelAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class TransportOrderOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static TransportOrderOperationResult Success() =>
        new() { Succeeded = true };

    public static TransportOrderOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static TransportOrderOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };

    public static TransportOrderOperationResult Failure(string key, string message) =>
        Failure(new Dictionary<string, string> { [key] = message });
}
