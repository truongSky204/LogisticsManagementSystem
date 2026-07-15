using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.TransportOrders;

public sealed class TransportOrderFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Mã đơn")]
    [Required(ErrorMessage = "Vui lòng nhập mã đơn.")]
    [StringLength(30, ErrorMessage = "Mã đơn không được vượt quá 30 ký tự.")]
    public string OrderCode { get; set; } = string.Empty;

    [Display(Name = "Khách hàng")]
    [Required(ErrorMessage = "Vui lòng chọn khách hàng.")]
    [Range(1, int.MaxValue, ErrorMessage = "Khách hàng không hợp lệ.")]
    public int? CustomerId { get; set; }

    [Display(Name = "Điểm lấy hàng")]
    [Required(ErrorMessage = "Vui lòng nhập điểm lấy hàng.")]
    [StringLength(500, ErrorMessage = "Điểm lấy hàng không được vượt quá 500 ký tự.")]
    public string PickupLocation { get; set; } = string.Empty;

    [Display(Name = "Điểm giao hàng")]
    [Required(ErrorMessage = "Vui lòng nhập điểm giao hàng.")]
    [StringLength(500, ErrorMessage = "Điểm giao hàng không được vượt quá 500 ký tự.")]
    public string DeliveryLocation { get; set; } = string.Empty;

    [Display(Name = "Phương tiện")]
    [Required(ErrorMessage = "Vui lòng chọn phương tiện.")]
    [Range(1, int.MaxValue, ErrorMessage = "Phương tiện không hợp lệ.")]
    public int? VehicleId { get; set; }

    [Display(Name = "Tài xế")]
    [Required(ErrorMessage = "Vui lòng chọn tài xế.")]
    [Range(1, int.MaxValue, ErrorMessage = "Tài xế không hợp lệ.")]
    public int? DriverId { get; set; }

    [Display(Name = "Ngày giao dự kiến")]
    [Required(ErrorMessage = "Vui lòng chọn ngày giao dự kiến.")]
    [DataType(DataType.Date)]
    public DateTime? ExpectedDeliveryDate { get; set; }

    [Display(Name = "Trạng thái đơn")]
    [EnumDataType(typeof(TransportOrderStatus), ErrorMessage = "Trạng thái đơn không hợp lệ.")]
    public TransportOrderStatus Status { get; set; } =
        TransportOrderStatus.PendingConfirmation;

    [Display(Name = "Thanh toán")]
    [EnumDataType(typeof(PaymentStatus), ErrorMessage = "Trạng thái thanh toán không hợp lệ.")]
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    public bool IsEdit { get; set; }
    public IReadOnlyList<TransportOrderReferenceOptionViewModel> Customers { get; set; } = [];
    public IReadOnlyList<TransportOrderReferenceOptionViewModel> Vehicles { get; set; } = [];
    public IReadOnlyList<TransportOrderReferenceOptionViewModel> Drivers { get; set; } = [];
    public IReadOnlyList<TransportOrderStatusOptionViewModel> Statuses { get; set; } = [];
    public IReadOnlyList<PaymentStatusOptionViewModel> PaymentStatuses { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(PickupLocation) &&
            !string.IsNullOrWhiteSpace(DeliveryLocation) &&
            string.Equals(
                PickupLocation.Trim(),
                DeliveryLocation.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "Điểm giao hàng phải khác điểm lấy hàng.",
                [nameof(DeliveryLocation)]);
        }
    }
}

public sealed class TransportOrderReferenceOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
    public bool IsCurrentlyEligible { get; init; }
}

public sealed class TransportOrderStatusOptionViewModel
{
    public TransportOrderStatus Value { get; init; }
    public required string DisplayName { get; init; }
}

public sealed class PaymentStatusOptionViewModel
{
    public PaymentStatus Value { get; init; }
    public required string DisplayName { get; init; }
}
