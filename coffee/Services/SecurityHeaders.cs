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
            headers["Cross-Origin-Opener-Policy"] = "same-origin-allow-popups";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(self)";
            headers["Content-Security-Policy"] =
                $"default-src 'self'; script-src 'self' 'nonce-{nonce}'; object-src 'none'; frame-src 'none'; script-src-attr 'none'; base-uri 'self'; " +
                "frame-ancestors 'none'; form-action 'self'; img-src 'self' data: blob: https://tile.openstreetmap.org; " +
                "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; " +
                $"connect-src 'self' {socketSource}";
            if (!context.Items.ContainsKey(StaticAsset) || headers.ContainsKey("Set-Cookie"))
                headers.CacheControl = "private, no-store";
            return Task.CompletedTask;
        });
        await next(context);
    }

    // Only the static file middleware can opt out of private caching.
    private static readonly object StaticAsset = new();

    public static void PrepareAsset(HttpContext context)
    {
        if (context.Response.StatusCode is not (200 or 206 or 304))
            return;

        var request = context.Request;
        var path = request.Path.Value!;
        context.Items[StaticAsset] = true;
        var policy = "no-cache";
        if (request.QueryString.HasValue &&
            (path.StartsWith("/css/", StringComparison.Ordinal) || path.StartsWith("/js/", StringComparison.Ordinal)) &&
            request.Query.Count == 1 && request.Query.ContainsKey("v"))
        {
            var versions = context.RequestServices.GetRequiredService<Microsoft.AspNetCore.Mvc.ViewFeatures.IFileVersionProvider>();
            if (versions.AddFileVersionToPath(request.PathBase, path) == path + request.QueryString.Value)
                policy = "public, max-age=31536000, immutable";
        }
        context.Response.Headers.CacheControl = policy;
    }
}
