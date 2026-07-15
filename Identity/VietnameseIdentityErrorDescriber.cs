using Microsoft.AspNetCore.Identity;

namespace TransportLogisticsManagement.Identity;

public sealed class VietnameseIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() =>
        Create(nameof(DefaultError), "Đã xảy ra lỗi. Vui lòng thử lại.");

    public override IdentityError ConcurrencyFailure() =>
        Create(nameof(ConcurrencyFailure), "Dữ liệu đã được thay đổi bởi người khác. Vui lòng tải lại trang.");

    public override IdentityError PasswordMismatch() =>
        Create(nameof(PasswordMismatch), "Mật khẩu hiện tại không đúng.");

    public override IdentityError InvalidToken() =>
        Create(nameof(InvalidToken), "Mã xác thực không hợp lệ.");

    public override IdentityError LoginAlreadyAssociated() =>
        Create(nameof(LoginAlreadyAssociated), "Thông tin đăng nhập này đã được liên kết với tài khoản khác.");

    public override IdentityError InvalidUserName(string? userName) =>
        Create(nameof(InvalidUserName), "Tên đăng nhập không hợp lệ.");

    public override IdentityError InvalidEmail(string? email) =>
        Create(nameof(InvalidEmail), "Địa chỉ email không hợp lệ.");

    public override IdentityError DuplicateUserName(string userName) =>
        Create(nameof(DuplicateUserName), "Tên đăng nhập đã được sử dụng.");

    public override IdentityError DuplicateEmail(string email) =>
        Create(nameof(DuplicateEmail), "Địa chỉ email đã được sử dụng.");

    public override IdentityError InvalidRoleName(string? role) =>
        Create(nameof(InvalidRoleName), "Tên vai trò không hợp lệ.");

    public override IdentityError DuplicateRoleName(string role) =>
        Create(nameof(DuplicateRoleName), "Vai trò đã tồn tại.");

    public override IdentityError UserAlreadyHasPassword() =>
        Create(nameof(UserAlreadyHasPassword), "Tài khoản đã có mật khẩu.");

    public override IdentityError UserLockoutNotEnabled() =>
        Create(nameof(UserLockoutNotEnabled), "Tài khoản chưa bật chức năng khóa đăng nhập.");

    public override IdentityError UserAlreadyInRole(string role) =>
        Create(nameof(UserAlreadyInRole), "Tài khoản đã thuộc vai trò này.");

    public override IdentityError UserNotInRole(string role) =>
        Create(nameof(UserNotInRole), "Tài khoản không thuộc vai trò này.");

    public override IdentityError PasswordTooShort(int length) =>
        Create(nameof(PasswordTooShort), $"Mật khẩu phải có ít nhất {length} ký tự.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Create(nameof(PasswordRequiresUniqueChars), $"Mật khẩu phải có ít nhất {uniqueChars} ký tự khác nhau.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Create(nameof(PasswordRequiresNonAlphanumeric), "Mật khẩu phải có ít nhất một ký tự đặc biệt.");

    public override IdentityError PasswordRequiresDigit() =>
        Create(nameof(PasswordRequiresDigit), "Mật khẩu phải có ít nhất một chữ số.");

    public override IdentityError PasswordRequiresLower() =>
        Create(nameof(PasswordRequiresLower), "Mật khẩu phải có ít nhất một chữ cái thường.");

    public override IdentityError PasswordRequiresUpper() =>
        Create(nameof(PasswordRequiresUpper), "Mật khẩu phải có ít nhất một chữ cái hoa.");

    public override IdentityError RecoveryCodeRedemptionFailed() =>
        Create(nameof(RecoveryCodeRedemptionFailed), "Mã khôi phục không hợp lệ.");

    private static IdentityError Create(string code, string description) => new()
    {
        Code = code,
        Description = description
    };
}
