namespace CafeDuaHau.Models;

public partial class AdminAccount
{
    public const string LoginVersionClaim = "admin_login_version";

    public AdminAccount() => UserName = PasswordHash = "";
}
