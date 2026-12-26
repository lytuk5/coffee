using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using CafeDuaHau.Data;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public sealed class AuditFilter(CafeDbContext db, ILogger<AuditFilter> log) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var controller = context.RouteData.Values["controller"]?.ToString();
        var admin = http.User.IsInRole("Admin");
        if (!HttpMethods.IsPost(http.Request.Method) || (!admin && controller != "Account"))
        {
            await next();
            return;
        }
        var actor = http.User.Identity?.Name ?? "Khách";
        var action = $"{controller}.{context.RouteData.Values["action"]}";
        if (controller == "AdminAccounts" && context.ActionArguments.TryGetValue("id", out var target) && target is Guid id)
            action += $" ({id:N})";
        var result = await next();
        actor = http.Items["AuthenticatedActor"] as string ?? actor;
        var outcome = result.Exception != null ? "Lỗi" :
            !context.ModelState.IsValid || result.Result is IStatusCodeActionResult { StatusCode: >= 400 } ||
            context.Controller is Controller mvc && mvc.TempData.Peek("Error") != null ? "Từ chối" :
            http.Items["AuthenticatedActor"] != null ? "Đã đăng nhập" : "Đã nhận yêu cầu";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO SecurityEvents(Actor,Activity,Outcome) VALUES({actor},{action},{outcome})
                """);
        }
        catch (Exception e) { log.LogError(e, "Cannot audit {Activity}", action); }
    }
}
