using TransportLogisticsManagement.ViewModels.Expenses;

namespace TransportLogisticsManagement.Services.Expenses;

public interface IExpenseService
{
    Task<ExpenseIndexViewModel> GetIndexAsync(
        ExpenseIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<ExpenseFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<ExpenseFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ExpenseDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<bool> PopulateFormOptionsAsync(
        ExpenseFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default);

    Task<ExpenseOperationResult> CreateAsync(
        ExpenseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<ExpenseOperationResult> UpdateAsync(
        ExpenseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<ExpenseOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class ExpenseOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static ExpenseOperationResult Success() => new() { Succeeded = true };
    public static ExpenseOperationResult NotFound() => new() { IsNotFound = true };

    public static ExpenseOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) => new() { Errors = errors };
}
