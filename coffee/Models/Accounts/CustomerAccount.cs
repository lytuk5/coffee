namespace CafeDuaHau.Models;

public partial class CustomerAccount
{
    public bool IsAccessLocked(DateTime utcNow) => IsLocked && (LockedUntilUtc == null || LockedUntilUtc > utcNow);

    public CustomerAccount()
    {
        Id = Guid.NewGuid();
        UserName = NormalizedUserName = PasswordHash = "";
    }
}
