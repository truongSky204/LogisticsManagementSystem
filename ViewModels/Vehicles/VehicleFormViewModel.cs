using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Vehicles;

public sealed class VehicleFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Mã phương tiện")]
    [Required(ErrorMessage = "Vui lòng nhập mã phương tiện.")]
    [StringLength(30, ErrorMessage = "Mã phương tiện không được vượt quá 30 ký tự.")]
    public string VehicleCode { get; set; } = string.Empty;

    [Display(Name = "Biển số xe")]
    [Required(ErrorMessage = "Vui lòng nhập biển số xe.")]
    [StringLength(20, ErrorMessage = "Biển số xe không được vượt quá 20 ký tự.")]
    public string LicensePlate { get; set; } = string.Empty;

    [Display(Name = "Loại xe")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn loại xe.")]
    public int VehicleTypeId { get; set; }

    [Display(Name = "Hãng xe")]
    [Required(ErrorMessage = "Vui lòng nhập hãng xe.")]
    [StringLength(100, ErrorMessage = "Hãng xe không được vượt quá 100 ký tự.")]
    public string Brand { get; set; } = string.Empty;

    [Display(Name = "Năm sản xuất")]
    [Range(1900, 2100, ErrorMessage = "Năm sản xuất không hợp lệ.")]
    public int ManufactureYear { get; set; } = DateTime.Today.Year;

    [Display(Name = "Tải trọng (tấn)")]
    [Range(0.01, 1_000_000, ErrorMessage = "Tải trọng phải lớn hơn 0.")]
    public decimal LoadCapacity { get; set; }

    [Display(Name = "Màu xe")]
    [StringLength(50, ErrorMessage = "Màu xe không được vượt quá 50 ký tự.")]
    public string? Color { get; set; }

    [Display(Name = "Ngày đăng kiểm")]
    [Required(ErrorMessage = "Vui lòng nhập ngày đăng kiểm.")]
    [DataType(DataType.Date)]
    public DateTime? RegistrationDate { get; set; }

    [Display(Name = "Ngày hết hạn đăng kiểm")]
    [Required(ErrorMessage = "Vui lòng nhập ngày hết hạn đăng kiểm.")]
    [DataType(DataType.Date)]
    public DateTime? RegistrationExpiryDate { get; set; }

    [Display(Name = "Trạng thái")]
    [EnumDataType(typeof(VehicleStatus), ErrorMessage = "Trạng thái phương tiện không hợp lệ.")]
    public VehicleStatus Status { get; set; } = VehicleStatus.Available;

    [Display(Name = "Ghi chú")]
    [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1.000 ký tự.")]
    public string? Notes { get; set; }

    public IReadOnlyList<VehicleTypeOptionViewModel> VehicleTypes { get; set; } = [];
    public IReadOnlyList<VehicleStatusOptionViewModel> Statuses { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ManufactureYear > DateTime.Today.Year + 1)
        {
            yield return new ValidationResult(
                "Năm sản xuất không được lớn hơn năm kế tiếp.",
                [nameof(ManufactureYear)]);
        }

        if (RegistrationDate.HasValue &&
            RegistrationExpiryDate.HasValue &&
            RegistrationDate.Value.Date > RegistrationExpiryDate.Value.Date)
        {
            yield return new ValidationResult(
                "Ngày đăng kiểm không được lớn hơn ngày hết hạn đăng kiểm.",
                [nameof(RegistrationExpiryDate)]);
        }
    }
}

public sealed class VehicleTypeOptionViewModel
{
    public int Id { get; init; }
    public required string Name { get; init; }
}

public sealed class VehicleStatusOptionViewModel
{
    public VehicleStatus Value { get; init; }
    public required string DisplayName { get; init; }
}
