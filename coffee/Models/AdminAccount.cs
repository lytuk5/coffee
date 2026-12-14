namespace CafeDuaHau.Models;

public class AdminAccount
{
    public const string LoginVersionClaim = "admin_login_version";

    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public long LoginVersion { get; set; }
}
