using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
public class AdminOrdersController(OrderRepository orders) : Controller
{
    public IActionResult Index(string? q, DateOnly? revenueDate, string? revenuePeriod, int page = 1)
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
        var result = orders.GetAll(q, page);
        ViewData["OrderPage"] = result.Page;
        ViewData["OrderPageCount"] = result.PageCount;
        return View(result.Orders);
    }

    [HttpPost]
    public IActionResult SetStatus(string id, OrderStatus? status, string? q, string? revenueDate, string? revenuePeriod,
        int page = 1)
    {
        var result = ModelState.IsValid && status is { } requestedStatus
            ? orders.SetStatus(id, requestedStatus)
            : OrderStatusUpdateResult.Unchanged;
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = status!.Value.Label();
        else
            TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
                ? "Không thể hủy đơn vì số lượng hoàn sẽ vượt giới hạn tồn kho. Hãy kiểm tra tồn kho rồi thử lại."
                : "Đơn hàng này không thể đổi trạng thái.";

        return RedirectToAction(nameof(Index), new { q, revenueDate, revenuePeriod, page });
    }
}
