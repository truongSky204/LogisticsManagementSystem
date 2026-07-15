using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Drivers;

public sealed class DriverFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Mã tài xế")]
    [Required(ErrorMessage = "Vui lòng nhập mã tài xế.")]
    [StringLength(30, ErrorMessage = "Mã tài xế không được vượt quá 30 ký tự.")]
    public string DriverCode { get; set; } = string.Empty;

    [Display(Name = "Họ và tên")]
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(150, ErrorMessage = "Họ và tên không được vượt quá 150 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Ngày sinh")]
    [Required(ErrorMessage = "Vui lòng chọn ngày sinh.")]
    [DataType(DataType.Date)]
    public DateTime? DateOfBirth { get; set; }

    [Display(Name = "Giới tính")]
    [Required(ErrorMessage = "Vui lòng chọn giới tính.")]
    [EnumDataType(typeof(DriverGender), ErrorMessage = "Giới tính không hợp lệ.")]
    public DriverGender? Gender { get; set; }

    [Display(Name = "CCCD")]
    [Required(ErrorMessage = "Vui lòng nhập số CCCD.")]
    [StringLength(20, ErrorMessage = "Số CCCD không được vượt quá 20 ký tự.")]
    public string CitizenIdentificationNumber { get; set; } = string.Empty;

    [Display(Name = "Địa chỉ")]
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
    [StringLength(500, ErrorMessage = "Địa chỉ không được vượt quá 500 ký tự.")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Số điện thoại")]
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [RegularExpression(
        @"^\+?(?:[0-9][\s().-]?){7,14}[0-9]$",
        ErrorMessage = "Số điện thoại phải có từ 8 đến 15 chữ số.")]
    [StringLength(20, ErrorMessage = "Số điện thoại không được vượt quá 20 ký tự.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(256, ErrorMessage = "Email không được vượt quá 256 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Số GPLX")]
    [Required(ErrorMessage = "Vui lòng nhập số GPLX.")]
    [StringLength(30, ErrorMessage = "Số GPLX không được vượt quá 30 ký tự.")]
    public string DrivingLicenseNumber { get; set; } = string.Empty;

    [Display(Name = "Hạng GPLX")]
    [Required(ErrorMessage = "Vui lòng nhập hạng GPLX.")]
    [StringLength(20, ErrorMessage = "Hạng GPLX không được vượt quá 20 ký tự.")]
    public string LicenseClass { get; set; } = string.Empty;

    [Display(Name = "Ngày cấp GPLX")]
    [Required(ErrorMessage = "Vui lòng chọn ngày cấp GPLX.")]
    [DataType(DataType.Date)]
    public DateTime? LicenseIssueDate { get; set; }

    [Display(Name = "Ngày hết hạn GPLX")]
    [Required(ErrorMessage = "Vui lòng chọn ngày hết hạn GPLX.")]
    [DataType(DataType.Date)]
    public DateTime? LicenseExpiryDate { get; set; }

    [Display(Name = "Trạng thái")]
    [EnumDataType(typeof(DriverStatus), ErrorMessage = "Trạng thái tài xế không hợp lệ.")]
    public DriverStatus Status { get; set; } = DriverStatus.Available;

    public IReadOnlyList<DriverGenderOptionViewModel> GenderOptions { get; set; } = [];
    public IReadOnlyList<DriverStatusOptionViewModel> Statuses { get; set; } = [];
    public IReadOnlyList<string> LicenseClassSuggestions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfBirth.HasValue && DateOfBirth.Value.Date > DateTime.Today)
        {
            yield return new ValidationResult(
                "Ngày sinh không được lớn hơn ngày hiện tại.",
                [nameof(DateOfBirth)]);
        }

        if (LicenseIssueDate.HasValue &&
            LicenseExpiryDate.HasValue &&
            LicenseIssueDate.Value.Date > LicenseExpiryDate.Value.Date)
        {
            yield return new ValidationResult(
                "Ngày cấp GPLX không được lớn hơn ngày hết hạn GPLX.",
                [nameof(LicenseExpiryDate)]);
        }
    }
}

public sealed class DriverGenderOptionViewModel
{
    public DriverGender Value { get; init; }
    public required string DisplayName { get; init; }
}

public sealed class DriverStatusOptionViewModel
{
    public DriverStatus Value { get; init; }
    public required string DisplayName { get; init; }
}
