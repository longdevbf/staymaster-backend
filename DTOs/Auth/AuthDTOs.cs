using System.ComponentModel.DataAnnotations;

namespace HotelManagement.API.DTOs.Auth;

public class RegisterCustomerRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên")] public string FullName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập email"), EmailAddress(ErrorMessage = "Email không hợp lệ")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")] public string Phone { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu"), MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")] public string Password { get; set; } = string.Empty;
    public string? Cccd { get; set; }
}

public class RegisterPartnerRequest
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên")] public string FullName { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập email"), EmailAddress(ErrorMessage = "Email không hợp lệ")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")] public string Phone { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu"), MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")] public string Password { get; set; } = string.Empty;
    public string? Cccd { get; set; }
}

public class LoginRequest
{
    /// <summary>Email hoặc số điện thoại đã đăng ký. Giữ tên "Email" để tương thích với client cũ.</summary>
    [Required(ErrorMessage = "Vui lòng nhập email hoặc số điện thoại")] public string Email { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")] public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email"), EmailAddress(ErrorMessage = "Email không hợp lệ")] public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    [Required(ErrorMessage = "Thiếu mã đặt lại mật khẩu")] public string Token { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu"), MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")] public string NewPassword { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới"), Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public UserInfo User { get; set; } = null!;
}

public class UserInfo
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Avatar { get; set; }
    public string Role { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")] public string CurrentPassword { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu"), MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")] public string NewPassword { get; set; } = string.Empty;
    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới"), Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp")] 
    public string ConfirmPassword { get; set; } = string.Empty;
}