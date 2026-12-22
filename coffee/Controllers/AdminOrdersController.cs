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
    public IActionResult RejectManualTransfer(string id, bool? reported, bool checkedStatement, int page = 1,
        string? q = null, OrderStatus? stage = null, string? payment = null)
    {
        if (ModelState.IsValid && checkedStatement && reported.HasValue &&
            orders.RejectManualTransfer(id, reported.Value, User.Identity?.Name ?? "Admin") == OrderStatusUpdateResult.Updated)
            TempData["Success"] = "Đã hủy đơn sau khi đối chiếu sao kê và hoàn tồn kho.";
        else
            TempData["Error"] = "Chưa thể hủy. Hãy tải lại đơn và kiểm tra sao kê.";
        return RedirectToAction(nameof(Index), new { q, stage, payment, page });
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
            ? orders.SetStatus(id, requestedStatus, transferConfirmed, expectedStatus, consumed, User.Identity?.Name ?? "Admin")
            : OrderStatusUpdateResult.Unchanged;
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = status!.Value.Label();
        else
            TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
                ? "Không thể hủy đơn vì số lượng hoàn sẽ vượt giới hạn tồn kho. Hãy kiểm tra tồn kho rồi thử lại."
                : "Không thể đổi trạng thái. Hãy tải lại đơn và kiểm tra trạng thái mới nhất. Với đơn chuyển khoản, hãy xác nhận đã nhận tiền trước khi đánh dấu đã giao.";

        return RedirectToAction(nameof(Index), new { q, stage, payment, page, waitingTransfer });
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Operations(string? tab, string? q, int page = 1) => View(orders.Operations(tab, q, page));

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
    public IActionResult LateTransfer([FromForm] string id, [FromForm] string? reference, [FromForm] int amount,
        [FromForm] bool checkedStatement)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();
        if (!ModelState.IsValid || !checkedStatement ||
            !orders.RecordLateTransfer(id, User.Identity?.Name ?? "Admin", reference, amount))
        {
            TempData["Error"] = "Chưa ghi nhận. Kiểm tra số tiền, mã giao dịch, trạng thái đơn và các giao dịch đã đối soát.";
            return RedirectToAction(nameof(History), new { id });
        }
        TempData["Success"] = "Đã ghi nhận tiền đến muộn. Đơn vẫn giữ trạng thái đã hủy. Hãy kiểm tra trước khi hoàn tiền cho khách.";
        return RedirectToAction(nameof(Operations), new { tab = "refunds", q = id });
    }

    [HttpPost]
    public IActionResult Refund([FromForm] string? id, [FromForm] string? reference, [FromForm] int amount,
        [FromForm] bool checkedStatement, string? q, int page = 1)
    {
        reference = reference?.Trim();
        string? error = null;
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(id) || amount <= 0 || !checkedStatement)
            error = "Kiểm tra số tiền và xác nhận đã chuyển trả qua ngân hàng.";
        else if (string.IsNullOrEmpty(reference) || reference.Length > 128 || reference.Any(char.IsControl) ||
                 !reference.Any(char.IsLetterOrDigit))
            error = "Nhập mã giao dịch hoàn tiền hợp lệ, tối đa 128 ký tự.";
        else if (!orders.ConfirmRefund(id, User.Identity?.Name ?? "Admin", reference, amount))
            error = "Chưa ghi nhận. Kiểm tra số tiền, trạng thái đơn và mã giao dịch trong mục Đã hoàn. Đừng chuyển lại tiền.";
        if (error != null) TempData["Error"] = error;
        else TempData["Success"] = "Đã ghi nhận hoàn tiền. Xem biên nhận trong mục Đã hoàn.";
        return RedirectToAction(nameof(Operations), new { tab = "refunds", q, page });
    }

    [HttpPost]
    public IActionResult Resolve([FromForm] long transactionId, [FromForm] string? outcome, [FromForm] string? resolution,
        [FromForm] bool checkedStatement, string? q, int page = 1)
    {
        resolution = resolution?.Trim();
        string? error = null;
        if (!ModelState.IsValid || !checkedStatement || transactionId <= 0 || outcome == null ||
            !OperationsPage.Outcomes.TryGetValue(outcome, out var label) || string.IsNullOrEmpty(resolution) || resolution.Length > 200)
            error = "Chọn kết quả, nhập ghi chú và xác nhận đã đối chiếu sao kê.";
        else if (!orders.Resolve(transactionId, User.Identity?.Name ?? "Admin", $"{label} · {resolution}"))
            error = "Giao dịch đã được xử lý hoặc không còn tồn tại. Hãy kiểm tra mục Đã đối soát.";
        if (error != null) TempData["Error"] = error;
        else TempData["Success"] = "Đã lưu kết quả đối soát. Trạng thái thanh toán của đơn được giữ nguyên.";
        return RedirectToAction(nameof(Operations), new { tab = "reviews", q, page });
    }
}
