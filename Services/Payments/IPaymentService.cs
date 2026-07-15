using TransportLogisticsManagement.ViewModels.Payments;

namespace TransportLogisticsManagement.Services.Payments;

public interface IPaymentService
{
    Task<PaymentIndexViewModel> GetIndexAsync(
        PaymentIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<PaymentFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<PaymentFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<PaymentDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<bool> PopulateFormOptionsAsync(
        PaymentFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default);

    Task<PaymentOperationResult> CreateAsync(
        PaymentFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<PaymentOperationResult> UpdateAsync(
        PaymentFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<PaymentOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class PaymentOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static PaymentOperationResult Success() => new() { Succeeded = true };
    public static PaymentOperationResult NotFound() => new() { IsNotFound = true };

    public static PaymentOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) => new() { Errors = errors };
}
