using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public class LoginForm
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(64)]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(256)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class RegisterForm : LoginForm
{
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(PhoneValidation.PhonePattern, ErrorMessage = PhoneValidation.PhoneError)]
    public string PhoneNumber { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Hai mật khẩu không khớp.")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class ChangeAdminPasswordForm
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
    [StringLength(256, ErrorMessage = "Mật khẩu tối đa 256 ký tự.")]
    [Display(Name = "Mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [StringLength(256, MinimumLength = 12, ErrorMessage = "Mật khẩu mới phải có từ 12 đến 256 ký tự.")]
    [Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới.")]
    [StringLength(256, ErrorMessage = "Mật khẩu tối đa 256 ký tự.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Hai mật khẩu mới không khớp.")]
    [Display(Name = "Nhập lại mật khẩu mới")]
    public string ConfirmPassword { get; set; } = "";
}

internal static class PhoneValidation
{
    public const string PhonePattern = "0[0-9]{9}";
    public const string PhoneError = "Số điện thoại phải có 10 chữ số và bắt đầu bằng 0.";
}
