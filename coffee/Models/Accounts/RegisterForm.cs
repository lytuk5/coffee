using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public class RegisterForm : LoginForm
{
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(PhoneValidation.PhonePattern, ErrorMessage = PhoneValidation.PhoneError)]
    public string PhoneNumber { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu.")]
    [Compare(nameof(Password), ErrorMessage = "Hai mật khẩu không khớp.")]
    public string ConfirmPassword { get; set; } = "";
}
