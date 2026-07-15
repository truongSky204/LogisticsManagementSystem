using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Common;

namespace TransportLogisticsManagement.Repositories.Payments;

public interface IPaymentRepository
{
    Task<IPaymentRepositoryTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default);

    Task<PagedResult<Payment>> GetPagedAsync(
        PaymentQuery query,
        CancellationToken cancellationToken = default);

    Task<Payment?> GetByIdAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentOrderReference>> GetOrderReferencesAsync(
        int? retainedPaymentId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PaymentReference>> GetCustomerReferencesAsync(
        CancellationToken cancellationToken = default);

    Task<TransportOrder?> GetOrderByIdAsync(
        int transportOrderId,
        bool asTracking,
        CancellationToken cancellationToken = default);

    Task<bool> HasOtherPaymentAsync(
        int transportOrderId,
        int? excludedPaymentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IPaymentRepositoryTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}

public sealed class PaymentQuery
{
    public string? SearchTerm { get; init; }
    public int? CustomerId { get; init; }
    public PaymentStatus? Status { get; init; }
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public string SortBy { get; init; } = "paymentDate";
    public bool SortDescending { get; init; } = true;
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record PaymentReference(int Id, string DisplayName);

public sealed record PaymentOrderReference(
    int Id,
    string OrderCode,
    int CustomerId,
    string CustomerDisplayName,
    PaymentStatus CurrentPaymentStatus);
