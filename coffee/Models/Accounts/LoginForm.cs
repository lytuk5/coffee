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
