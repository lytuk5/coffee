using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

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
