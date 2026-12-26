using System.Security.Cryptography;
using System.Text;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

public sealed partial class AdminAccountsController
{
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, [FromQuery] MemberHistoryQuery filter,
        [FromServices] OrderRepository orders, CancellationToken ct)
    {
        var account = await DirectoryRows(null, null, null, DateTime.UtcNow)
            .SingleOrDefaultAsync(c => c.Id == id, ct);
        if (account == null) return NotFound();

        var note = await database.CustomerAccounts.Where(c => c.Id == id)
            .Select(c => c.StaffNote).SingleOrDefaultAsync(ct);
        var history = database.Orders.AsNoTracking().IgnoreAutoIncludes()
            .Where(o => o.CustomerAccountId == id || o.AssistedCustomerId == id);
        var counts = await history.GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        var favorites = await MemberSpending.ForMember(database, id)
            .SelectMany(o => o.Items)
            .GroupBy(item => item.Name)
            .Select(g => new { Name = g.Key, Quantity = g.Sum(i => (long)i.Quantity) })
            .OrderByDescending(x => x.Quantity).ThenBy(x => x.Name).Take(3)
            .Select(x => new FavoriteItem(x.Name, x.Quantity)).ToListAsync(ct);

        string? error = !ModelState.IsValid ? "Vui lòng kiểm tra ngày, trạng thái và số trang." :
            filter.From > filter.To ? "Ngày bắt đầu phải bằng hoặc trước ngày kết thúc." : null;
        if (error != null) history = history.Where(o => false);
        if (filter.Status is { } status) history = history.Where(o => o.Status == status);
        // New rows have UTC timestamps. Older orders store only a local Vietnamese timestamp.
        if (filter.From is { } from && from > DateOnly.MinValue)
        {
            var local = from.ToDateTime(TimeOnly.MinValue);
            var utc = local.AddHours(-7);
            history = history.Where(o => o.CreatedAtUtc.HasValue ? o.CreatedAtUtc >= utc : o.CreatedAt >= local);
        }
        if (filter.To is { } to && to < DateOnly.MaxValue)
        {
            var local = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var utc = local.AddHours(-7);
            history = history.Where(o => o.CreatedAtUtc.HasValue ? o.CreatedAtUtc < utc : o.CreatedAt < local);
        }
        const int size = OrderRepository.HistoryPageSize;
        var matches = await history.CountAsync(ct);
        var pages = Math.Max(1, (int)Math.Ceiling(matches / (double)size));
        filter.OrderPage = Math.Clamp(filter.OrderPage, 1, pages);
        var rows = await history
            .OrderByDescending(o => o.CreatedAtUtc.HasValue ? o.CreatedAtUtc.Value.AddHours(7) : o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .Skip((filter.OrderPage - 1) * size).Take(size)
            .Select(o => new MemberOrder(o.Id, o.CreatedAtUtc.HasValue ? o.CreatedAtUtc.Value.AddHours(7) : o.CreatedAt,
                o.Status, o.TotalAmount, o.AssistedCustomerId == id,
                database.OrderEvents.Any(e => e.OrderId == o.Id && e.IsRefund))).ToListAsync(ct);

        return View(new AccountDetails(account, orders.GetPoints(id), !account.IsLocked && chat.IsOnline(id.ToString("N")),
            counts.GetValueOrDefault(OrderStatus.Delivered), counts.GetValueOrDefault(OrderStatus.Cancelled),
            favorites, note, NoteRevision(note), filter, rows, matches, pages, error));
    }

    // LoginVersion changes for authentication events only. An internal note must not sign a customer out.
    private static string NoteRevision(string? note) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(note ?? "")));

    [HttpPost]
    public async Task<IActionResult> UpdateNote([FromForm] Guid id, [FromForm] string? staffNote,
        [FromForm] string? revision, [FromQuery] MemberHistoryQuery filter, CancellationToken ct)
    {
        if (id == Guid.Empty || !Request.Form.ContainsKey("staffNote") || string.IsNullOrEmpty(revision))
            return BadRequest();

        var member = database.CustomerAccounts.Where(c => c.Id == id);
        var current = await member.Select(c => new { c.StaffNote }).SingleOrDefaultAsync(ct);
        if (current == null) return NotFound();
        var note = string.IsNullOrWhiteSpace(staffNote) ? null : staffNote.Trim().ReplaceLineEndings("\n");
        if (note is { Length: > 1000 })
            TempData["Error"] = "Ghi chú tối đa 1.000 ký tự. Nội dung cũ vẫn được giữ nguyên.";
        else
        {
            // SQL Server's default comparison may ignore case or accents.
            var unchanged = database.Database.IsSqlServer() && current.StaffNote != null
                ? member.Where(c => EF.Functions.Collate(c.StaffNote!, "Latin1_General_100_BIN2") == current.StaffNote)
                : member.Where(c => c.StaffNote == current.StaffNote);
            if (revision == NoteRevision(current.StaffNote) &&
                await unchanged.ExecuteUpdateAsync(update => update.SetProperty(c => c.StaffNote, note), ct) == 1)
                TempData["Success"] = note == null ? "Đã xóa ghi chú nội bộ." : "Đã lưu ghi chú nội bộ.";
            else
                TempData["Error"] = "Ghi chú vừa thay đổi. Vui lòng kiểm tra nội dung mới trước khi sửa tiếp.";
        }
        return RedirectToAction(nameof(Details), filter.HistoryRoute(id));
    }
}
