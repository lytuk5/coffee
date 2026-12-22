using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

public partial class AdminOrdersController
{
    [HttpGet, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
    public async Task<IActionResult> Revenue(DateOnly? from, DateOnly? to, string? export, CancellationToken token)
    {
        var today = OrderRepository.VietnamToday;
        var end = to?.ToDateTime(TimeOnly.MinValue) ?? today;
        var start = from?.ToDateTime(TimeOnly.MinValue) ?? (end.Year > 1 ? end.AddDays(-13) : today);
        if (!ModelState.IsValid || end > today || start > end || start.Year < 1901 || (end-start).Days >= 366)
        {
            TempData["Error"]="Chọn khoảng thời gian hợp lệ, tối đa 366 ngày và không sau hôm nay.";
            return RedirectToAction(nameof(Revenue));
        }
        var previous = start.AddDays(-(end-start).Days-1);
        var until = end.AddDays(1);
        var utcStart = start.AddHours(-7);
        var utcEnd = until.AddHours(-7);
        var rows = await database.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.Delivered &&
                ((o.DeliveredAtUtc >= utcStart && o.DeliveredAtUtc < utcEnd) ||
                 (o.DeliveredAtUtc == null && o.UpdatedAt >= start && o.UpdatedAt < until)))
            .Select(o => new { o.Id, o.DeliveredAtUtc, o.UpdatedAt, o.TotalAmount, o.DeliveryFee, o.PaymentMethod, o.Items })
            .ToListAsync(token);
        var all = rows.Select(o => new Sale(o.Id, o.DeliveredAtUtc?.AddHours(7) ?? o.UpdatedAt,
            o.TotalAmount == 0 ? "Miễn phí" : o.PaymentMethod == "transfer" ? "Chuyển khoản" : "Tiền mặt",
            o.TotalAmount, o.DeliveryFee, o.Items)).OrderByDescending(s => s.At).ToList();
        var report = new RevenueReport(start, end, all);
        if (export=="excel")
            return File(report.Excel(),"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Doanh-thu-{start:yyyyMMdd}-{end:yyyyMMdd}.xlsx");
        // Aggregate orders separately from portions so multi-line orders count once.
        // Excel does not need any comparison data.
        var priorStartUtc = previous.AddHours(-7);
        var prior = database.Orders.AsNoTracking().Where(o => o.Status == OrderStatus.Delivered &&
            ((o.DeliveredAtUtc >= priorStartUtc && o.DeliveredAtUtc < utcStart) ||
             (o.DeliveredAtUtc == null && o.UpdatedAt >= previous && o.UpdatedAt < start)));
        var totals = await prior.GroupBy(o => o.Status)
            .Select(g => new { Count = g.Count(), Amount = g.Sum(o => (long)o.TotalAmount) })
            .SingleOrDefaultAsync(token);
        if (totals != null)
        {
            report.PreviousCount = totals.Count;
            report.PreviousTotal = totals.Amount;
            report.PreviousUnits = await prior.SelectMany(o => o.Items)
                .SumAsync(line => (long)line.Quantity, token);
        }
        var ids=report.Products.Take(5).Select(p=>p.Id).ToArray();
        if (ids.Length>0)
            report.Images=await database.MenuItems.AsNoTracking().Where(i=>ids.Contains(i.Id))
                .ToDictionaryAsync(i=>i.Id,i=>i.ImageUrl,token);
        return View(report);
    }
}
