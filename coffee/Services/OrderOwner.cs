using System.Security.Cryptography;

namespace CafeDuaHau.Services;

public readonly record struct OrderOwner(Guid? AccountId, string? GuestKey)
{
    private static string CookieName(HttpContext context) =>
        context.User.IsInRole("Admin") ? ".DuaHau.AdminPurchases" : ".DuaHau.GuestOrders";

    public bool IsEmpty => AccountId is null && string.IsNullOrEmpty(GuestKey);
    public string? CheckoutKey => AccountId?.ToString("N") ?? GuestKey;

    public static OrderOwner From(HttpContext context)
    {
        if (context.User.IsInRole("Customer"))
            return new(CustomerIdentity.GetId(context.User), null);

        if (context.User.Identity?.IsAuthenticated == true && !context.User.IsInRole("Admin"))
            return default;

        var key = context.Request.Cookies[CookieName(context)];
        return key is { Length: 64 } && key.All(Uri.IsHexDigit) ? new(null, key) : default;
    }

    public static void SetGuestCookie(HttpContext context, string? existingKey = null)
    {
        var key = existingKey ?? Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        context.Response.Cookies.Append(CookieName(context), key, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps,
            MaxAge = TimeSpan.FromDays(30)
        });
    }
}
