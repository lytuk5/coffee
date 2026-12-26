using System.Security.Claims;

namespace CafeDuaHau.Services;

public static class CustomerIdentity
{
    public const string PendingBonusKey = "PendingRegistrationBonus";
    public const string LoginVersionClaim = "customer_login_version";

    // A public change marker for open tabs. Never use it for authorization.
    public static string ViewScope(ClaimsPrincipal user)
    {
        var session = user.FindFirstValue("session_id");
        return session == null ? "guest" : Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(session)));
    }

    public static Guid GetId(ClaimsPrincipal customer) =>
        Guid.ParseExact(customer.FindFirstValue(ClaimTypes.NameIdentifier)!, "N");
}
