using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Expenses;

public interface IExpenseRepository
{
    Task<IExpenseRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<Expense>> GetPagedAsync(
        ExpenseQuery query,
        CancellationToken cancellationToken = default);

    Task<Expense?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExpenseReference>> GetVehicleReferencesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExpenseTripReference>> GetTripReferencesAsync(
        CancellationToken cancellationToken = default);

    Task<bool> VehicleExistsAsync(
        int vehicleId,
        CancellationToken cancellationToken = default);

    Task<ExpenseTripReference?> GetTripReferenceAsync(
        int tripId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Expense expense, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IExpenseRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class ExpenseQuery
{
    public string? SearchTerm { get; init; }
    public ExpenseType? ExpenseType { get; init; }
    public int? VehicleId { get; init; }
    public int? TripId { get; init; }
    public DateTimeOffset? CreatedFrom { get; init; }
    public DateTimeOffset? CreatedToExclusive { get; init; }
    public string SortBy { get; init; } = "createdAt";
    public bool SortDescending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record ExpenseReference(int Id, string DisplayName);

public sealed record ExpenseTripReference(
    int Id,
    string TripCode,
    int VehicleId,
    string VehicleDisplayName);
