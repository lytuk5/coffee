using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public class RegisterForm : LoginForm
{
    [Display(Name = "Họ và tên")]
    [StringLength(100, ErrorMessage = "Họ và tên tối đa 100 ký tự.")]
    [RegularExpression(@"[^\p{Cc}\p{Zl}\p{Zp}]+", ErrorMessage = "Vui lòng nhập họ và tên trên một dòng.")]
    public string? FullName
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(PhoneValidation.PhonePattern, ErrorMessage = PhoneValidation.PhoneError)]
    public string PhoneNumber { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Hai mật khẩu không khớp.")]
    public string ConfirmPassword { get; set; } = "";
}
