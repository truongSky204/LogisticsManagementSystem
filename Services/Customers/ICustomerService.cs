using TransportLogisticsManagement.ViewModels.Customers;

namespace TransportLogisticsManagement.Services.Customers;

public interface ICustomerService
{
    Task<CustomerIndexViewModel> GetIndexAsync(
        CustomerIndexQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<CustomerFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default);

    Task<CustomerFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<CustomerDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task PopulateFormOptionsAsync(
        CustomerFormViewModel viewModel,
        CancellationToken cancellationToken = default);

    Task<CustomerOperationResult> CreateAsync(
        CustomerFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<CustomerOperationResult> UpdateAsync(
        CustomerFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);

    Task<CustomerOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerOperationResult
{
    public bool Succeeded { get; private init; }
    public bool IsNotFound { get; private init; }
    public IReadOnlyDictionary<string, string> Errors { get; private init; } =
        new Dictionary<string, string>();

    public static CustomerOperationResult Success() => new() { Succeeded = true };

    public static CustomerOperationResult NotFound() =>
        new() { IsNotFound = true };

    public static CustomerOperationResult Failure(
        IReadOnlyDictionary<string, string> errors) =>
        new() { Errors = errors };

    public static CustomerOperationResult Failure(string key, string message) =>
        Failure(new Dictionary<string, string> { [key] = message });
}
