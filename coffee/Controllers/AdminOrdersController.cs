using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
public class AdminOrdersController(OrderRepository orders, CafeDbContext database) : Controller
{
    public IActionResult Index(string? q, DateOnly? revenueDate, string? revenuePeriod, int page = 1, bool waitingTransfer = false)
    {
        var date = revenueDate ?? DateOnly.FromDateTime(OrderRepository.VietnamToday);
        var monthly = revenuePeriod == "month";
        var start = new DateTime(date.Year, date.Month, monthly ? 1 : date.Day);
        var end = (monthly ? date.Year == 9999 && date.Month == 12 : date == DateOnly.MaxValue)
            ? DateTime.MaxValue
            : monthly ? start.AddMonths(1) : start.AddDays(1);
        ViewData["RevenueDate"] = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        ViewData["RevenuePeriod"] = monthly ? "month" : "day";
        ViewData["RevenueLabel"] = start.ToString(monthly ? "MM/yyyy" : "dd/MM/yyyy",
            System.Globalization.CultureInfo.InvariantCulture);
        ViewData["RevenueTotal"] = orders.GetRevenue(start, end);
        ViewData["Query"] = q?.Trim();
        ViewData["WaitingTransfer"] = waitingTransfer;
        var result = orders.GetAll(q, page, waitingTransfer);
        ViewData["OrderPage"] = result.Page;
        ViewData["OrderPageCount"] = result.PageCount;
        var ids = result.Orders.Where(o => o.AssistedCustomerId.HasValue).Select(o => o.AssistedCustomerId!.Value).Distinct().ToList();
        ViewData["Recipients"] = ids.Count == 0 ? new Dictionary<Guid, string>() :
            database.CustomerAccounts.Where(c => ids.Contains(c.Id)).ToDictionary(c => c.Id, c => c.UserName);
        return View(result.Orders);
    }

    [HttpPost]
    public IActionResult ConfirmTransfer(string id, string? q, string? revenueDate, string? revenuePeriod,
        int page = 1, bool waitingTransfer = false)
    {
        if (ModelState.IsValid && orders.ConfirmTransfer(id))
            TempData["Success"] = "Đã xác nhận nhận tiền chuyển khoản.";
        else
            TempData["Error"] = "Đơn này không còn chờ xác nhận chuyển khoản.";

        return RedirectToAction(nameof(Index), new { q, revenueDate, revenuePeriod, page, waitingTransfer });
    }

    [HttpPost]
    public IActionResult SetStatus(string id, OrderStatus? status, string? q, string? revenueDate, string? revenuePeriod,
        int page = 1, bool waitingTransfer = false, bool transferConfirmed = false)
    {
        var result = ModelState.IsValid && status is { } requestedStatus
            ? orders.SetStatus(id, requestedStatus, transferConfirmed)
            : OrderStatusUpdateResult.Unchanged;
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = status!.Value.Label();
        else
            TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
                ? "Không thể hủy đơn vì số lượng hoàn sẽ vượt giới hạn tồn kho. Hãy kiểm tra tồn kho rồi thử lại."
                : "Không thể đổi trạng thái. Với đơn chuyển khoản, hãy xác nhận đã nhận tiền trước khi đánh dấu đã giao.";

        return RedirectToAction(nameof(Index), new { q, revenueDate, revenuePeriod, page, waitingTransfer });
    }
}
