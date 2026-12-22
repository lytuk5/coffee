using Microsoft.AspNetCore.Antiforgery;
using System.Text.Encodings.Web;

namespace CafeDuaHau.Services;

// A new browser entry must not receive a previous visitor's HTML before checking for open tabs.
public sealed class GuestVisit(RequestDelegate next)
{
    public const string ChatKey = "guest:chat";

    public async Task InvokeAsync(HttpContext context, IAntiforgery antiforgery)
    {
        var request = context.Request;
        if (context.User.Identity?.IsAuthenticated != true && request.Path.StartsWithSegments("/cafe-chat"))
        {
            var guest = context.Session.GetString(ChatKey);
            if (guest == null && request.Path == "/cafe-chat/negotiate" && HttpMethods.IsPost(request.Method))
            {
                guest = Guid.NewGuid().ToString("N");
                context.Session.SetString(ChatKey, guest);
                await context.Session.CommitAsync(context.RequestAborted);
            }
            if (!Guid.TryParseExact(guest, "N", out var id))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
            context.Items[ChatKey] = id;
        }
        if (request.Cookies.ContainsKey(".DuaHau.GuestOrders"))
            context.Response.Cookies.Delete(".DuaHau.GuestOrders");
        if (context.User.Identity?.IsAuthenticated != true &&
            HttpMethods.IsGet(request.Method) &&
            request.Headers["Sec-Fetch-Dest"] == "document" &&
            // Chrome can restore a document with same-origin headers after the last
            // browser window closed. Only a live navigation marks the next request.
            (request.Headers["Sec-Fetch-Site"] != "same-origin" || request.Cookies["coffee.nav"] != "1") &&
            (context.Session.GetString(ChatKey) != null ||
             context.Session.GetString(OrderOwner.GuestSessionKey) != null ||
             context.Session.GetString(CartService.GuestCartKey) != null))
        {
            context.Response.Headers.CacheControl = "no-store";
            var internalVisit = request.Headers["Sec-Fetch-Site"] == "same-origin" ? "1" : "0";
            var token = antiforgery.GetAndStoreTokens(context).RequestToken!;
            var root = HtmlEncoder.Default.Encode(request.PathBase.Value ?? "");
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync($"""
                <!doctype html><html lang="vi"><head><meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <meta name="theme-color" content="#f7faf8">
                <title>Đang mở Dưa Hấu Coffee</title></head>
                <body style="margin:0;background:#f7faf8;color:#075540;display:grid;min-height:100svh;place-items:center;font:500 1rem system-ui">
                <div style="text-align:center"><strong>Dưa Hấu Coffee</strong>
                <p role="status">Đang kiểm tra phiên mua hàng…</p></div>
                <script src="{root}/js/guest-visit.js" data-reset="{root}/Cart/NewGuestVisit"
                    data-internal="{internalVisit}" data-token="{HtmlEncoder.Default.Encode(token)}"></script></body></html>
                """);
            return;
        }
        await next(context);
    }
}
