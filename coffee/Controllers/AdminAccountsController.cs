using CafeDuaHau.Data;
using CafeDuaHau.Hubs;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed partial class AdminAccountsController(CafeDbContext database, ChatGuard chat) : Controller
{
    private static DateTime MonthStartUtc(DateTime utcNow)
    {
        var local = utcNow.AddHours(7);
        return new DateTime(local.Year, local.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddHours(-7);
    }

    private IQueryable<CustomerAccount> FindCustomers(string? query)
    {
        var accounts = database.CustomerAccounts.AsNoTracking();
        if (string.IsNullOrWhiteSpace(query)) return accounts;
        var name = query.Trim().ToUpperInvariant();
        var phone = CheckoutViewModel.NormalizePhone(query);
        return accounts.Where(c => c.NormalizedUserName.Contains(name)
            || (c.FullName != null && c.FullName.ToUpper().Contains(name))
            || (c.PhoneNumber != null && c.PhoneNumber.Contains(phone)));
    }

    // Perform filtering, sorting and pagination in SQL. A timed lock expires even when no job runs.
    private IQueryable<AccountRow> DirectoryRows(string? q, string? state, string? sort, DateTime now)
    {
        var customers = FindCustomers(q);
        var monthStart = MonthStartUtc(now);
        customers = state switch
        {
            "locked" => customers.Where(c => c.IsLocked && (c.LockedUntilUtc == null || c.LockedUntilUtc > now)),
            "active" => customers.Where(c => !c.IsLocked || c.LockedUntilUtc <= now),
            "new" => customers.Where(c => c.RegisteredAtUtc >= monthStart && c.RegisteredAtUtc <= now),
            _ => customers
        };
        var delivered = MemberSpending.Delivered(database);
        var rows = customers.Select(c => new AccountRow
        {
            Id = c.Id, UserName = c.UserName, FullName = c.FullName, PhoneNumber = c.PhoneNumber,
            LoginVersion = c.LoginVersion, RegisteredAtUtc = c.RegisteredAtUtc, LastLoginUtc = c.LastLoginUtc,
            IsLocked = c.IsLocked && (c.LockedUntilUtc == null || c.LockedUntilUtc > now),
            LockReason = c.LockReason, LockedUntilUtc = c.LockedUntilUtc,
            OrderCount = database.Orders.Count(o => o.CustomerAccountId == c.Id || o.AssistedCustomerId == c.Id),
            Spending = delivered.Where(o => o.CustomerAccountId == c.Id || o.AssistedCustomerId == c.Id)
                .Sum(o => (long)o.TotalAmount)
        });
        return (sort switch
        {
            "orders" => rows.OrderByDescending(c => c.OrderCount),
            "spending" => rows.OrderByDescending(c => c.Spending),
            "recent" => rows.OrderByDescending(c => c.RegisteredAtUtc),
            "oldest" => rows.OrderBy(c => c.RegisteredAtUtc == null).ThenBy(c => c.RegisteredAtUtc),
            "login" => rows.OrderByDescending(c => c.LastLoginUtc),
            _ => rows.OrderBy(c => c.UserName)
        }).ThenBy(c => c.Id);
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? state, string? sort, int page = 1)
    {
        var ct = HttpContext.RequestAborted;
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if (q?.Length > 100) return BadRequest();
        if (state is not ("active" or "locked" or "new")) state = null;
        if (sort is not ("orders" or "spending" or "recent" or "oldest" or "login")) sort = null;
        var now = DateTime.UtcNow;
        var start = MonthStartUtc(now);
        var counts = await FindCustomers(q).GroupBy(_ => 1).Select(g => new
        {
            Total = g.Count(),
            Locked = g.Count(c => c.IsLocked && (c.LockedUntilUtc == null || c.LockedUntilUtc > now)),
            New = g.Count(c => c.RegisteredAtUtc >= start && c.RegisteredAtUtc <= now)
        }).SingleOrDefaultAsync(ct);
        var total = counts?.Total ?? 0;
        var locked = counts?.Locked ?? 0;
        var added = counts?.New ?? 0;
        var matching = state switch { "locked" => locked, "active" => total - locked, "new" => added, _ => total };
        var pages = Math.Max(1, (int)Math.Ceiling(matching / (double)AccountDirectory.PageSize));
        page = Math.Clamp(page, 1, pages);
        var rows = await DirectoryRows(q, state, sort, now)
            .Skip((page - 1) * AccountDirectory.PageSize).Take(AccountDirectory.PageSize).ToListAsync(ct);
        foreach (var row in rows) row.Online = !row.IsLocked && chat.IsOnline(row.Id.ToString("N"));
        return View(new AccountDirectory(rows, q, state, sort, page, pages, total, locked, added, matching));
    }

    [HttpPost]
    public async Task<IActionResult> Phone([FromForm] Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty) return BadRequest();
        var phone = await database.CustomerAccounts.Where(c => c.Id == id)
            .Select(c => c.PhoneNumber).SingleOrDefaultAsync(ct);
        return string.IsNullOrWhiteSpace(phone) ? NotFound() : Content(phone, "text/plain");
    }

    [HttpPost]
    public Task<IActionResult> Lock([FromForm] Guid id, [FromForm] long? version,
        [FromForm] string? reason, [FromForm] int? hours)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 300 || hours is not (0 or 1 or 24 or 168 or 720))
        {
            TempData["Error"] = "Hãy nhập lý do khóa (tối đa 300 ký tự) và chọn thời hạn.";
            return Task.FromResult<IActionResult>(BackToDirectory());
        }
        return ChangeAccess(id, version, true, "Đã khóa tài khoản và đăng xuất trên mọi thiết bị.",
            reason.Trim(), hours.Value);
    }

    [HttpPost]
    public Task<IActionResult> Unlock([FromForm] Guid id, [FromForm] long? version) =>
        ChangeAccess(id, version, false, "Đã mở khóa. Khách có thể đăng nhập lại.");

    [HttpPost]
    public Task<IActionResult> LogoutAll([FromForm] Guid id, [FromForm] long? version) =>
        ChangeAccess(id, version, null, "Đã đăng xuất tài khoản trên mọi thiết bị.");

    private async Task<IActionResult> ChangeAccess(Guid id, long? version, bool? locked, string message,
        string? reason = null, int hours = 0)
    {
        if (!ModelState.IsValid || id == Guid.Empty || version == null) return BadRequest();
        var now = DateTime.UtcNow;
        var requireLocked = locked == false;
        DateTime? until = hours == 0 ? null : now.AddHours(hours);
        var current = database.CustomerAccounts.Where(c =>
            c.Id == id && c.LoginVersion == version &&
            (c.IsLocked && (c.LockedUntilUtc == null || c.LockedUntilUtc > now)) == requireLocked);
        var affected = await current.ExecuteUpdateAsync(update =>
        {
            update.SetProperty(c => c.LoginVersion, c => c.LoginVersion + 1);
            if (locked.HasValue)
            {
                update.SetProperty(c => c.IsLocked, locked.Value);
                update.SetProperty(c => c.LockReason, reason);
                update.SetProperty(c => c.LockedUntilUtc, until);
            }
        }, HttpContext.RequestAborted);
        if (affected == 1)
        {
            chat.Disconnect(id.ToString("N"));
            TempData["Success"] = message;
        }
        else
            TempData["Error"] = "Tài khoản đã thay đổi hoặc không còn tồn tại. Vui lòng kiểm tra lại.";
        return BackToDirectory();
    }

    private RedirectToActionResult BackToDirectory() => RedirectToAction(nameof(Index), new
    {
        q = Request.Form["q"].ToString(), state = Request.Form["state"].ToString(),
        sort = Request.Form["sort"].ToString(), page = int.TryParse(Request.Form["page"], out var page) ? page : 1
    });
}
