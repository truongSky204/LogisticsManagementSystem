using System.ComponentModel.DataAnnotations;

namespace TransportLogisticsManagement.ViewModels.Users;

public abstract class UserFormViewModel
{
    [Display(Name = "Tên đăng nhập")]
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(
        100,
        MinimumLength = 3,
        ErrorMessage = "Tên đăng nhập phải có từ 3 đến 100 ký tự.")]
    [RegularExpression(
        @"^[a-zA-Z0-9._@+-]+$",
        ErrorMessage = "Tên đăng nhập chỉ được chứa chữ cái không dấu, chữ số và các ký tự . _ @ + -.")]
    public string UserName { get; set; } = string.Empty;

    [Display(Name = "Họ và tên")]
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(150, ErrorMessage = "Họ và tên không được vượt quá 150 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(256, ErrorMessage = "Email không được vượt quá 256 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Số điện thoại")]
    [Phone(ErrorMessage = "Số điện thoại không đúng định dạng.")]
    [StringLength(20, ErrorMessage = "Số điện thoại không được vượt quá 20 ký tự.")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Vai trò")]
    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    public string RoleName { get; set; } = string.Empty;

    [Display(Name = "Cho phép hoạt động")]
    public bool IsActive { get; set; } = true;

    public IReadOnlyList<UserRoleOptionViewModel> RoleOptions { get; set; } = [];
}

public sealed class CreateUserViewModel : UserFormViewModel
{
    [Display(Name = "Mật khẩu ban đầu")]
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu ban đầu.")]
    [DataType(DataType.Password)]
    [StringLength(
        100,
        MinimumLength = 8,
        ErrorMessage = "Mật khẩu phải có từ 8 đến 100 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Xác nhận mật khẩu")]
    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class EditUserViewModel : UserFormViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    public bool IsCurrentUser { get; set; }
}

public sealed class AssignRoleViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    public string UserName { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string CurrentRoleDisplayName { get; init; } = string.Empty;

    [Display(Name = "Vai trò mới")]
    [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
    public string RoleName { get; set; } = string.Empty;

    public IReadOnlyList<UserRoleOptionViewModel> RoleOptions { get; set; } = [];
}
