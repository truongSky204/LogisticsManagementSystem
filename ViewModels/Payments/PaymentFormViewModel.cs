using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Payments;

public sealed class PaymentFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Đơn vận chuyển")]
    [Required(ErrorMessage = "Vui lòng chọn đơn vận chuyển.")]
    [Range(1, int.MaxValue, ErrorMessage = "Đơn vận chuyển không hợp lệ.")]
    public int? TransportOrderId { get; set; }

    [Display(Name = "Khách hàng")]
    [Required(ErrorMessage = "Đơn vận chuyển chưa có khách hàng hợp lệ.")]
    [Range(1, int.MaxValue, ErrorMessage = "Khách hàng không hợp lệ.")]
    public int? CustomerId { get; set; }

    [Display(Name = "Số tiền")]
    [Required(ErrorMessage = "Vui lòng nhập số tiền.")]
    [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ErrorMessage = "Số tiền phải lớn hơn 0.")]
    public decimal? Amount { get; set; }

    [Display(Name = "Ngày thanh toán")]
    [Required(ErrorMessage = "Vui lòng chọn ngày thanh toán.")]
    [DataType(DataType.Date)]
    public DateTime? PaymentDate { get; set; }

    [Display(Name = "Trạng thái")]
    [EnumDataType(typeof(PaymentStatus), ErrorMessage = "Trạng thái không hợp lệ.")]
    public PaymentStatus Status { get; set; } = PaymentStatus.Unpaid;

    public bool IsEdit { get; set; }
    public bool IsOrderLocked { get; set; }
    public string? CustomerDisplayName { get; set; }
    public IReadOnlyList<PaymentOrderOptionViewModel> Orders { get; set; } = [];
    public IReadOnlyList<PaymentStatusOptionViewModel> Statuses { get; set; } = [];
}

public sealed class PaymentOrderOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
    public int CustomerId { get; init; }
    public required string CustomerDisplayName { get; init; }
    public PaymentStatus CurrentPaymentStatus { get; init; }
}

public sealed class PaymentStatusOptionViewModel
{
    public PaymentStatus Value { get; init; }
    public required string DisplayName { get; init; }
}
