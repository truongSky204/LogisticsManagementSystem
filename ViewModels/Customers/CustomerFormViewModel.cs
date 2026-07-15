using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Customers;

public sealed class CustomerFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Mã khách hàng")]
    [Required(ErrorMessage = "Vui lòng nhập mã khách hàng.")]
    [StringLength(30, ErrorMessage = "Mã khách hàng không được vượt quá 30 ký tự.")]
    public string CustomerCode { get; set; } = string.Empty;

    [Display(Name = "Tên khách hàng")]
    [Required(ErrorMessage = "Vui lòng nhập tên khách hàng.")]
    [StringLength(200, ErrorMessage = "Tên khách hàng không được vượt quá 200 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Người liên hệ")]
    [Required(ErrorMessage = "Vui lòng nhập người liên hệ.")]
    [StringLength(150, ErrorMessage = "Người liên hệ không được vượt quá 150 ký tự.")]
    public string ContactPerson { get; set; } = string.Empty;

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

    [Display(Name = "Địa chỉ")]
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
    [StringLength(500, ErrorMessage = "Địa chỉ không được vượt quá 500 ký tự.")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Loại khách hàng")]
    [Required(ErrorMessage = "Vui lòng nhập loại khách hàng.")]
    [StringLength(100, ErrorMessage = "Loại khách hàng không được vượt quá 100 ký tự.")]
    public string CustomerType { get; set; } = string.Empty;

    [Display(Name = "Trạng thái")]
    [EnumDataType(typeof(CustomerStatus), ErrorMessage = "Trạng thái khách hàng không hợp lệ.")]
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;

    public IReadOnlyList<string> CustomerTypeSuggestions { get; set; } = [];
    public IReadOnlyList<CustomerStatusOptionViewModel> Statuses { get; set; } = [];
}

public sealed class CustomerStatusOptionViewModel
{
    public CustomerStatus Value { get; init; }
    public required string DisplayName { get; init; }
}
