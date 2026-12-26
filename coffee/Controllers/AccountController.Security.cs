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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Audit(CancellationToken ct) =>
        View(await database.SecurityEvents.AsNoTracking().OrderByDescending(e => e.Id)
            .Take(100).ToListAsync(ct));

    [Authorize(Roles = "Admin"), HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ExportAudit([FromForm] long[] ids, CancellationToken ct)
    {
        // Use the exact rows selected on screen, even if another request has just been logged.
        if (!ModelState.IsValid || ids.Length is < 1 or > 100) return BadRequest();
        var rows = await database.SecurityEvents.AsNoTracking().Where(e => ids.Contains(e.Id))
            .OrderByDescending(e => e.Id).ToListAsync(ct);
        if (rows.Count != ids.Length) return BadRequest();

        using var book = new ClosedXML.Excel.XLWorkbook();
        var sheet = book.Worksheets.Add("Nhật ký bảo mật");
        string[] headings = ["Mã bản ghi", "Thời gian (GMT+7)", "Tài khoản", "Hành động / Đường dẫn", "Kết quả"];
        for (int col = 0; col < headings.Length; col++)
            sheet.Cell(1, col + 1).Value = headings[col];
        int line = 1;
        foreach (var row in rows)
        {
            line++;
            sheet.Cell(line, 1).Value = row.Id.ToString();
            sheet.Cell(line, 2).Value = row.OccurredUtc.AddHours(7);
            sheet.Cell(line, 3).Value = row.Actor;
            sheet.Cell(line, 4).Value = row.Activity;
            sheet.Cell(line, 5).Value = row.Outcome;
        }
        sheet.Range(1, 1, 1, 5).Style.Font.SetBold().Font.SetFontColor(ClosedXML.Excel.XLColor.White);
        sheet.Range(1, 1, 1, 5).Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#10543F");
        sheet.Column(1).Width = 17;
        sheet.Column(2).Width = 26;
        sheet.Column(2).Style.DateFormat.Format = "dd/mm/yyyy hh:mm:ss";
        sheet.Column(3).Width = 32;
        sheet.Column(4).Width = 68;
        sheet.Column(5).Width = 26;
        sheet.SheetView.FreezeRows(1);
        sheet.Range(1, 1, line, 5).SetAutoFilter();
        using var output = new MemoryStream();
        book.SaveAs(output);
        return File(output.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"nhat-ky-bao-mat-{DateTime.UtcNow.AddHours(7):yyyyMMdd-HHmmss}.xlsx");
    }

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
