using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

public partial class AccountController
{
    [Authorize, HttpPost]
    public async Task<IActionResult> LogoutAll()
    {
        if (User.IsInRole("Admin"))
            await database.AdminAccounts.Where(a => a.UserName == User.Identity!.Name)
                .ExecuteUpdateAsync(u => u.SetProperty(a => a.LoginVersion, a => a.LoginVersion + 1));
        else
        {
            var id = CustomerIdentity.GetId(User);
            await database.CustomerAccounts.Where(c => c.Id == id)
                .ExecuteUpdateAsync(u => u.SetProperty(c => c.LoginVersion, c => c.LoginVersion + 1));
        }
        chat.Disconnect(User.IsInRole("Admin") ? "admin" : CustomerIdentity.GetId(User).ToString("N"));
        return await Logout();
    }

    [Authorize(Roles = "Admin"), HttpGet]
    public IActionResult Security()
    {
        var id = database.AdminAccounts.Where(a => a.UserName == User.Identity!.Name).Select(a => a.Id).Single();
        return View(new FactorSetup(null, null, null, security.Enabled(id)));
    }

    [Authorize(Roles = "Admin"), HttpGet]
    public IActionResult Audit() => View(database.Database.SqlQueryRaw<SecurityEvent>(
        "SELECT TOP (100) OccurredUtc, Actor, Activity, Outcome FROM SecurityEvents ORDER BY Id DESC").ToList());

    [Authorize(Roles = "Admin"), HttpPost, EnableRateLimiting("account-login")]
    public async Task<IActionResult> Security(string password, string? token, string? code)
    {
        var admin = database.AdminAccounts.AsNoTracking().Single(a => a.UserName == User.Identity!.Name);
        var enabled = security.Enabled(admin.Id);
        if (ModelState.IsValid && PasswordMatches(admin, admin.PasswordHash, password))
        {
            if (!enabled && token == null) return View(security.Begin(admin));
            if (enabled && security.Disable(admin, code ?? "", User.HasClaim("recovered","1")))
            {
                chat.Disconnect("admin");
                return await Logout();
            }
            if (!enabled && token != null && code is { Length: 6 } &&
                security.Enable(admin, token, code) is string recovery)
            {
                chat.Disconnect("admin");
                await Logout();
                HttpContext.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
                return View(new FactorSetup(null, null, recovery, true));
            }
        }
        ModelState.AddModelError("", "Kiểm tra mật khẩu và mã mới. Mã thiết lập chỉ có hiệu lực 5 phút.");
        return View(new FactorSetup(null, null, null, enabled));
    }
}
