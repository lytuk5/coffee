using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public sealed class ResetPasswordForm
{
    [Required(ErrorMessage = "Vui lòng nhập mã SMS.")]
    [RegularExpression(@"^[0-9]{4,10}$", ErrorMessage = "Mã SMS không hợp lệ.")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [StringLength(256, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có từ 8 đến 256 ký tự.")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu mới.")]
    [StringLength(256)]
    [Compare(nameof(Password), ErrorMessage = "Hai mật khẩu không khớp.")]
    public string ConfirmPassword { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
