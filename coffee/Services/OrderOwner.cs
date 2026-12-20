using System.Security.Cryptography;

namespace CafeDuaHau.Services;

public readonly record struct OrderOwner(Guid? AccountId, string? GuestKey)
{
    internal const string GuestSessionKey = "guest:orders";
    private const string AdminCookie = ".DuaHau.AdminPurchases";

    public bool IsEmpty => AccountId is null && string.IsNullOrEmpty(GuestKey);
    public string? CheckoutKey => AccountId?.ToString("N") ?? GuestKey;

    public static OrderOwner From(HttpContext context)
    {
        if (context.User.IsInRole("Customer"))
            return new(CustomerIdentity.GetId(context.User), null);

        if (context.User.Identity?.IsAuthenticated == true && !context.User.IsInRole("Admin"))
            return default;

        var key = context.User.IsInRole("Admin")
            ? context.Request.Cookies[AdminCookie]
            : context.Session.GetString(GuestSessionKey);
        return key is { Length: 64 } && key.All(Uri.IsHexDigit) ? new(null, key) : default;
    }

    public static void RememberOwner(HttpContext context, string? existingKey = null)
    {
        var key = existingKey ?? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        if (!context.User.IsInRole("Admin"))
        {
            context.Session.SetString(GuestSessionKey, key);
            return;
        }
        context.Response.Cookies.Append(AdminCookie, key, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = TimeSpan.FromDays(30)
        });
    }
}
