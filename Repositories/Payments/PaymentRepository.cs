using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Payments;

public sealed class PaymentRepository(ApplicationDbContext dbContext)
    : IPaymentRepository
{
    public async Task<IPaymentRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        return new PaymentRepositoryTransaction(transaction);
    }

    public async Task<PagedResult<Payment>> GetPagedAsync(
        PaymentQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Payment> payments = dbContext.Payments
            .AsNoTracking()
            .Include(payment => payment.TransportOrder)
            .Include(payment => payment.Customer);

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            payments = payments.Where(payment =>
                payment.TransportOrder.OrderCode.Contains(searchTerm) ||
                payment.Customer.CustomerCode.Contains(searchTerm) ||
                payment.Customer.Name.Contains(searchTerm));
        }

        if (query.CustomerId.HasValue)
        {
            payments = payments.Where(payment =>
                payment.CustomerId == query.CustomerId.Value);
        }

        if (query.Status.HasValue)
        {
            payments = payments.Where(payment => payment.Status == query.Status.Value);
        }

        if (query.DateFrom.HasValue)
        {
            payments = payments.Where(payment => payment.PaymentDate >= query.DateFrom.Value);
        }

        if (query.DateTo.HasValue)
        {
            payments = payments.Where(payment => payment.PaymentDate <= query.DateTo.Value);
        }

        var totalItems = await payments.CountAsync(cancellationToken);
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)query.PageSize);
        var effectivePage = totalPages == 0
            ? 1
            : Math.Clamp(query.Page, 1, totalPages);

        payments = ApplySorting(payments, query.SortBy, query.SortDescending);

        var items = await payments
            .Skip((effectivePage - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Payment>
        {
            Items = items,
            TotalItems = totalItems,
            Page = effectivePage,
            PageSize = query.PageSize
        };
    }

    public async Task<Payment?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Payment> query = dbContext.Payments
            .Include(payment => payment.TransportOrder)
            .Include(payment => payment.Customer);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            payment => payment.Id == id,
            cancellationToken);
    }

    public async Task<IReadOnlyList<PaymentOrderReference>> GetOrderReferencesAsync(
        int? retainedPaymentId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TransportOrders
            .AsNoTracking()
            .Where(order =>
                (order.Status != TransportOrderStatus.Cancelled ||
                 (retainedPaymentId.HasValue && dbContext.Payments.Any(payment =>
                     payment.Id == retainedPaymentId.Value &&
                     payment.TransportOrderId == order.Id))) &&
                (!dbContext.Payments.Any(payment =>
                    payment.TransportOrderId == order.Id) ||
                 (retainedPaymentId.HasValue && dbContext.Payments.Any(payment =>
                     payment.Id == retainedPaymentId.Value &&
                     payment.TransportOrderId == order.Id))))
            .OrderByDescending(order => order.CreatedAt)
            .ThenBy(order => order.OrderCode)
            .Select(order => new PaymentOrderReference(
                order.Id,
                order.OrderCode,
                order.CustomerId,
                $"{order.Customer.CustomerCode} - {order.Customer.Name}",
                order.PaymentStatus))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PaymentReference>> GetCustomerReferencesAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.CustomerCode)
            .ThenBy(customer => customer.Name)
            .Select(customer => new PaymentReference(
                customer.Id,
                $"{customer.CustomerCode} - {customer.Name}"))
            .ToListAsync(cancellationToken);
    }

    public async Task<TransportOrder?> GetOrderByIdAsync(
        int transportOrderId,
        bool asTracking,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TransportOrder> query = dbContext.TransportOrders
            .Include(order => order.Customer);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(
            order => order.Id == transportOrderId,
            cancellationToken);
    }

    public Task<bool> HasOtherPaymentAsync(
        int transportOrderId,
        int? excludedPaymentId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Payments
            .AsNoTracking()
            .AnyAsync(
                payment =>
                    payment.TransportOrderId == transportOrderId &&
                    (!excludedPaymentId.HasValue || payment.Id != excludedPaymentId.Value),
                cancellationToken);
    }

    public Task AddAsync(
        Payment payment,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Payments.AddAsync(payment, cancellationToken).AsTask();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<Payment> ApplySorting(
        IQueryable<Payment> query,
        string sortBy,
        bool descending)
    {
        IOrderedQueryable<Payment> sortedQuery = (sortBy, descending) switch
        {
            ("order", false) => query.OrderBy(payment => payment.TransportOrder.OrderCode),
            ("order", true) => query.OrderByDescending(payment => payment.TransportOrder.OrderCode),
            ("customer", false) => query.OrderBy(payment => payment.Customer.Name),
            ("customer", true) => query.OrderByDescending(payment => payment.Customer.Name),
            ("amount", false) => query.OrderBy(payment => payment.Amount),
            ("amount", true) => query.OrderByDescending(payment => payment.Amount),
            ("paymentDate", false) => query.OrderBy(payment => payment.PaymentDate),
            ("status", false) => query.OrderBy(payment => payment.Status),
            ("status", true) => query.OrderByDescending(payment => payment.Status),
            _ => query.OrderByDescending(payment => payment.PaymentDate)
        };

        return sortedQuery.ThenByDescending(payment => payment.Id);
    }

    private sealed class PaymentRepositoryTransaction(
        IDbContextTransaction transaction) : IPaymentRepositoryTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
