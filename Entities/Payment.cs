using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.Entities;

public sealed class Payment
{
    public int Id { get; set; }
    public int TransportOrderId { get; set; }
    public TransportOrder TransportOrder { get; set; } = null!;
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
