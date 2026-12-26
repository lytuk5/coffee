using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public sealed record LoginLockNotice(string Reason, DateTime? UntilUtc)
{
    public string Title => "Tài khoản đã bị khóa";

    public static LoginLockNotice Create(string? reason, DateTime? untilUtc) =>
        new(string.IsNullOrWhiteSpace(reason) ? "Quán chưa ghi nhận lý do khóa tài khoản này." : reason.Trim(),
            untilUtc is DateTime until ? DateTime.SpecifyKind(until, DateTimeKind.Utc) : null);
}

public sealed record LockedSession(string Scope, LoginLockNotice Notice);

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
