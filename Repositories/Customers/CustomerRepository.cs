using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Customers;

public sealed class CustomerRepository(ApplicationDbContext dbContext)
    : ICustomerRepository
{
    public async Task<ICustomerRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new CustomerRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<Customer>> GetPagedAsync(
        CustomerQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Customer> customers = dbContext.Set<Customer>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            customers = customers.Where(customer =>
                customer.Name.Contains(searchTerm) ||
                customer.CustomerCode.Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(query.CustomerType))
        {
            customers = customers.Where(customer =>
                customer.CustomerType == query.CustomerType);
        }

        var totalItems = await customers.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        customers = ApplySorting(customers, query.SortBy, query.SortDescending);

        var items = await customers
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Customer>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<Customer?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Customer> query = dbContext.Set<Customer>();

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            customer => customer.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<string>> GetCustomerTypesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<Customer>()
            .AsNoTracking()
            .Select(customer => customer.CustomerType)
            .Distinct()
            .OrderBy(customerType => customerType)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> CustomerCodeExistsAsync(
        string customerCode,
        int? excludedCustomerId = null,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<Customer>()
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                customer =>
                    customer.CustomerCode == customerCode &&
                    (!excludedCustomerId.HasValue ||
                     customer.Id != excludedCustomerId.Value),
                cancellationToken);
    }

    public Task AddAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Set<Customer>()
            .AddAsync(customer, cancellationToken)
            .AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Customer> ApplySorting(
        IQueryable<Customer> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<Customer> sortedQuery = (sortBy, descending) switch
        {
            ("name", false) => query.OrderBy(customer => customer.Name),
            ("name", true) => query.OrderByDescending(customer => customer.Name),
            ("contactPerson", false) => query.OrderBy(customer => customer.ContactPerson),
            ("contactPerson", true) => query.OrderByDescending(customer => customer.ContactPerson),
            ("phoneNumber", false) => query.OrderBy(customer => customer.PhoneNumber),
            ("phoneNumber", true) => query.OrderByDescending(customer => customer.PhoneNumber),
            ("email", false) => query.OrderBy(customer => customer.Email),
            ("email", true) => query.OrderByDescending(customer => customer.Email),
            ("address", false) => query.OrderBy(customer => customer.Address),
            ("address", true) => query.OrderByDescending(customer => customer.Address),
            ("customerType", false) => query.OrderBy(customer => customer.CustomerType),
            ("customerType", true) => query.OrderByDescending(customer => customer.CustomerType),
            ("status", false) => query.OrderBy(customer => customer.Status),
            ("status", true) => query.OrderByDescending(customer => customer.Status),
            ("customerCode", true) => query.OrderByDescending(customer => customer.CustomerCode),
            _ => query.OrderBy(customer => customer.CustomerCode)
        };

        return sortedQuery.ThenBy(customer => customer.Id);
    }

    private sealed class CustomerRepositoryTransaction(IDbContextTransaction transaction)
        : ICustomerRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
