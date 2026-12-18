using System.Security.Cryptography;

namespace CafeDuaHau.Services;

public sealed class SecurityHeaders(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18));
        context.Items["CspNonce"] = nonce;
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            var socket = context.Request.IsHttps ? "wss" : "ws";
            var host = context.Request.Host;
            var socketSource = Uri.CheckHostName(host.Host.Trim('[', ']')) != UriHostNameType.Unknown
                ? $"{socket}://{host.ToUriComponent()}" : "";
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(self)";
            headers["Content-Security-Policy"] =
                $"default-src 'self'; script-src 'self' 'nonce-{nonce}'; object-src 'none'; base-uri 'self'; " +
                "frame-ancestors 'none'; form-action 'self'; img-src 'self' data: blob: https://tile.openstreetmap.org; " +
                "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; " +
                $"connect-src 'self' {socketSource}";
            if (context.GetRouteValue("controller") is "Admin" or "AdminOrders" or "Orders" or "Account"
                or "PaymentSettings" or "Cart" || context.Response.ContentType?.StartsWith("text/html") == true)
                headers.CacheControl = "private, no-store";
            return Task.CompletedTask;
        });
        await next(context);
    }
}
