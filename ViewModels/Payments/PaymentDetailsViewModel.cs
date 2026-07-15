using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Payments;

public sealed class PaymentDetailsViewModel
{
    public int Id { get; init; }
    public required string OrderCode { get; init; }
    public required string CustomerCode { get; init; }
    public required string CustomerName { get; init; }
    public decimal Amount { get; init; }
    public DateTime PaymentDate { get; init; }
    public PaymentStatus Status { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
