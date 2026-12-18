using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public sealed class ForgotPasswordForm
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
    [StringLength(64)]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(PhoneValidation.PhonePattern, ErrorMessage = PhoneValidation.PhoneError)]
    public string PhoneNumber { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
