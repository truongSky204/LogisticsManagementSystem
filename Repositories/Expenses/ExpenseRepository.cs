using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Expenses;

public sealed class ExpenseRepository(ApplicationDbContext dbContext)
    : IExpenseRepository
{
    public async Task<IExpenseRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new ExpenseRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<Expense>> GetPagedAsync(
        ExpenseQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Expense> expenses = dbContext.Expenses
            .AsNoTracking()
            .Include(expense => expense.Vehicle)
            .Include(expense => expense.Trip);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            expenses = expenses.Where(expense =>
                expense.Vehicle.VehicleCode.Contains(searchTerm) ||
                expense.Vehicle.LicensePlate.Contains(searchTerm) ||
                (expense.Trip != null && expense.Trip.TripCode.Contains(searchTerm)) ||
                (expense.Notes != null && expense.Notes.Contains(searchTerm)));
        }

        if (query.ExpenseType.HasValue)
        {
            expenses = expenses.Where(expense =>
                expense.ExpenseType == query.ExpenseType.Value);
        }

        if (query.VehicleId.HasValue)
        {
            expenses = expenses.Where(expense => expense.VehicleId == query.VehicleId.Value);
        }

        if (query.TripId.HasValue)
        {
            expenses = expenses.Where(expense => expense.TripId == query.TripId.Value);
        }

        if (query.CreatedFrom.HasValue)
        {
            expenses = expenses.Where(expense => expense.CreatedAt >= query.CreatedFrom.Value);
        }

        if (query.CreatedToExclusive.HasValue)
        {
            expenses = expenses.Where(expense =>
                expense.CreatedAt < query.CreatedToExclusive.Value);
        }

        var totalItems = await expenses.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        expenses = ApplySorting(expenses, query.SortBy, query.SortDescending);

        var items = await expenses
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Expense>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<Expense?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Expense> query = dbContext.Expenses
            .Include(expense => expense.Vehicle)
            .Include(expense => expense.Trip);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            expense => expense.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseReference>> GetVehicleReferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Vehicles
            .AsNoTracking()
            .OrderBy(vehicle => vehicle.VehicleCode)
            .ThenBy(vehicle => vehicle.LicensePlate)
            .Select(vehicle => new ExpenseReference(
                vehicle.Id,
                $"{vehicle.VehicleCode} - {vehicle.LicensePlate}"))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExpenseTripReference>> GetTripReferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Trips
            .AsNoTracking()
            .OrderByDescending(trip => trip.CreatedAt)
            .ThenBy(trip => trip.TripCode)
            .Select(trip => new ExpenseTripReference(
                trip.Id,
                trip.TripCode,
                trip.VehicleId,
                $"{trip.Vehicle.VehicleCode} - {trip.Vehicle.LicensePlate}"))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> VehicleExistsAsync(
        int vehicleId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Vehicles
            .AsNoTracking()
            .AnyAsync(vehicle => vehicle.Id == vehicleId, cancellationToken);
    }

    public Task<ExpenseTripReference?> GetTripReferenceAsync(
        int tripId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Trips
            .AsNoTracking()
            .Where(trip => trip.Id == tripId)
            .Select(trip => new ExpenseTripReference(
                trip.Id,
                trip.TripCode,
                trip.VehicleId,
                $"{trip.Vehicle.VehicleCode} - {trip.Vehicle.LicensePlate}"))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task AddAsync(
        Expense expense,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Expenses.AddAsync(expense, cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Expense> ApplySorting(
        IQueryable<Expense> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<Expense> sortedQuery = (sortBy, descending) switch
        {
            ("expenseType", false) => query.OrderBy(expense => expense.ExpenseType),
            ("expenseType", true) => query.OrderByDescending(expense => expense.ExpenseType),
            ("trip", false) => query.OrderBy(expense => expense.Trip!.TripCode),
            ("trip", true) => query.OrderByDescending(expense => expense.Trip!.TripCode),
            ("vehicle", false) => query.OrderBy(expense => expense.Vehicle.VehicleCode),
            ("vehicle", true) => query.OrderByDescending(expense => expense.Vehicle.VehicleCode),
            ("amount", false) => query.OrderBy(expense => expense.Amount),
            ("amount", true) => query.OrderByDescending(expense => expense.Amount),
            ("createdAt", false) => query.OrderBy(expense => expense.CreatedAt),
            _ => query.OrderByDescending(expense => expense.CreatedAt)
        };

        return sortedQuery.ThenByDescending(expense => expense.Id);
    }

    private sealed class ExpenseRepositoryTransaction(
        IDbContextTransaction transaction) : IExpenseRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
