using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
public partial class AdminOrdersController(OrderRepository orders, CafeDbContext database, IWebHostEnvironment environment) : Controller
{
    [HttpPost]
    public IActionResult ReviewCancellation(string id, Guid requestId, bool? approve, bool? paid,
        bool? reported, bool checkedStatement, string? q, [FromForm(Name = "consumed")] Dictionary<string, int>? consumed, int page = 1, OrderStatus? stage = null, string? payment = null)
    {
        var result = ModelState.IsValid && approve.HasValue && paid.HasValue && reported.HasValue
            ? orders.ReviewCancellation(id, requestId, approve.Value, paid.Value, reported.Value,
                checkedStatement, User.Identity?.Name ?? "Admin", consumed)
            : OrderStatusUpdateResult.Unchanged;
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = approve == true
                ? paid == true ? "Đã duyệt hủy. Cần hoàn tiền cho khách." : "Đã duyệt hủy và cập nhật tồn kho."
                : "Đã từ chối yêu cầu hủy. Đơn tiếp tục được xử lý.";
        else TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
            ? "Không thể hoàn tồn kho. Yêu cầu hủy vẫn đang chờ xử lý."
            : "Không áp dụng quyết định này. Vui lòng kiểm tra lại đơn và trạng thái thanh toán trước khi xử lý tiếp.";
        return RedirectToAction(nameof(Index), new { q, page, stage, payment });
    }

    public IActionResult Index(string? q, int page = 1, OrderStatus? stage = null, string? payment = null, bool waitingTransfer = false)
    {
        ViewData["OpenClaims"] = database.DeliveryClaims.Count(c => c.RepliedUtc == null);
        var result = orders.Dashboard(q, page, stage, waitingTransfer ? "waiting" : payment);
        var ids = result.Rows.Where(o => o.AssistedCustomerId.HasValue)
            .Select(o => o.AssistedCustomerId!.Value).Distinct().ToList();
        if (ids.Count > 0)
            result.Recipients = database.CustomerAccounts.Where(c => ids.Contains(c.Id)).ToDictionary(c => c.Id, c => c.UserName);
        var items = result.Rows.Select(o => o.Items.FirstOrDefault()?.ItemId).OfType<string>().Distinct().ToList();
        if (items.Count > 0)
            result.Images = database.MenuItems.Where(m => items.Contains(m.Id))
                .Select(m => new { m.Id, m.ImageUrl }).ToDictionary(m => m.Id,
                    m => MenuImages.Thumbnail(environment, Url, m.ImageUrl));
        return View(result);
    }

    [HttpPost]
    public IActionResult RejectManualTransfer(string id, bool? reported, bool checkedStatement, int page = 1)
    {
        if (ModelState.IsValid && checkedStatement && reported.HasValue &&
            orders.RejectManualTransfer(id, reported.Value, User.Identity?.Name ?? "Admin") == OrderStatusUpdateResult.Updated)
            TempData["Success"] = "Đã hủy đơn sau khi đối chiếu sao kê và hoàn tồn kho.";
        else
            TempData["Error"] = "Chưa thể hủy. Hãy tải lại đơn và kiểm tra sao kê.";
        return RedirectToAction(nameof(Index), new { page });
    }

    [HttpPost]
    public IActionResult ConfirmManualTransfer(string id, string? q, OrderStatus? stage, string? payment, int page = 1, [FromForm] bool checkedStatement = false)
    {
        if (checkedStatement)
            TempData["Error"] = "Bạn đã đánh dấu chưa nhận tiền. Hãy kiểm tra lại sao kê trước khi xác nhận thanh toán.";
        else if (ModelState.IsValid && orders.ConfirmManualTransfer(id, User.Identity?.Name ?? "Admin"))
            TempData["Success"] = "Đã xác nhận nhận đủ tiền chuyển khoản.";
        else
            TempData["Error"] = "Đơn không còn chờ xác nhận thủ công. Hãy kiểm tra trạng thái đơn.";
        return RedirectToAction(nameof(Index), new { q, stage, payment, page });
    }

    [HttpPost]
    public IActionResult SetStatus(string id, OrderStatus? status, string? q, OrderStatus? stage, string? payment,
        int page = 1, bool waitingTransfer = false, bool transferConfirmed = false, OrderStatus? expectedStatus = null, [FromForm(Name = "consumed")] Dictionary<string, int>? consumed = null)
    {
        var result = ModelState.IsValid && status is { } requestedStatus
            ? orders.SetStatus(id, requestedStatus, transferConfirmed, expectedStatus, consumed)
            : OrderStatusUpdateResult.Unchanged;
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = status!.Value.Label();
        else
            TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
                ? "Không thể hủy đơn vì số lượng hoàn sẽ vượt giới hạn tồn kho. Hãy kiểm tra tồn kho rồi thử lại."
                : "Không thể đổi trạng thái. Hãy tải lại đơn và kiểm tra trạng thái mới nhất. Với đơn chuyển khoản, hãy xác nhận đã nhận tiền trước khi đánh dấu đã giao.";

        return RedirectToAction(nameof(Index), new { q, stage, payment, page, waitingTransfer });
    }

    public IActionResult Operations(int page = 1) => View(orders.Operations(Math.Clamp(page, 1, 1000000)));

    public IActionResult History(string id)
    {
        var order = database.Orders.AsNoTracking().SingleOrDefault(o => o.Id == id);
        if (order == null) return NotFound();
        ViewData["IncidentOrder"] = order;
        ViewData["OrderId"] = id;
        return View(orders.History(id));
    }

    [HttpPost]
    public IActionResult Incident(string id, string kind, string note, string? itemId, int? quantity)
    {
        var ok = ModelState.IsValid && orders.RecordIncident(id, kind, note, itemId, quantity, User.Identity?.Name ?? "Admin");
        TempData[ok ? "Success" : "Error"] = ok ? "Đã lưu vào nhật ký đơn." : "Kiểm tra loại sự cố, món, số phần và ghi chú.";
        return RedirectToAction(nameof(History), new { id });
    }

    [HttpPost]
    public IActionResult Refund(string id, string reference)
    {
        var ok = ModelState.IsValid && reference.Trim().Length is > 0 and <= 128 &&
            orders.ConfirmRefund(id, User.Identity?.Name ?? "Admin", reference.Trim());
        TempData[ok ? "Success" : "Error"] = ok ? "Đã ghi nhận hoàn tiền." : "Kiểm tra mã hoàn tiền và trạng thái đơn.";
        return RedirectToAction(nameof(Operations));
    }

    [HttpPost]
    public IActionResult Resolve(long transactionId, string resolution)
    {
        var ok = ModelState.IsValid && resolution.Trim().Length is > 0 and <= 256 &&
            orders.Resolve(transactionId, User.Identity?.Name ?? "Admin", resolution.Trim());
        TempData[ok ? "Success" : "Error"] = ok ? "Đã lưu kết quả đối soát." : "Kiểm tra giao dịch và kết quả đối soát.";
        return RedirectToAction(nameof(Operations));
    }
}
