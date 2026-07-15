using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Customers;

public interface ICustomerRepository
{
    Task<ICustomerRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<Customer>> GetPagedAsync(
        CustomerQuery query,
        CancellationToken cancellationToken = default);

    Task<Customer?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetCustomerTypesAsync(
        CancellationToken cancellationToken = default);

    Task<bool> CustomerCodeExistsAsync(
        string customerCode,
        int? excludedCustomerId = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICustomerRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class CustomerQuery
{
    public string? SearchTerm { get; init; }
    public string? CustomerType { get; init; }
    public string SortBy { get; init; } = "customerCode";
    public bool SortDescending { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
