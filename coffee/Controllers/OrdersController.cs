using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace CafeDuaHau.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdersController(OrderRepository orders, CafeDbContext database, CartService cart, BankTransfer bankTransfer, IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Stages([FromQuery] string[] ids) =>
        Json(orders.Stages(OrderOwner.From(HttpContext), ids.Take(OrderRepository.HistoryPageSize).ToArray()));

    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("order-lookup")]
    public async Task<IActionResult> Lookup([FromForm] string? lookup)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Index));
        var input = lookup?.Trim() ?? "";
        ViewData["LookupInput"] = input.Length <= 33 ? input : "";
        ViewData["LookupFailed"] = true;
        var code = input.TrimStart('#').ToLowerInvariant();
        var phone = new string(input.Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-').ToArray());
        var byPhone = phone.Length == 10 && phone.StartsWith('0') && phone.All(char.IsAsciiDigit);
        var byCode = code.Length is 6 or 32 && code.All(Uri.IsHexDigit);
        if (input.Length <= 33 && (byPhone || byCode))
        {
            var query = database.Orders.AsNoTracking()
                .Where(o => o.CustomerAccountId == null && o.AssistedCustomerId == null);
            if (byPhone)
                query = query.Where(o => o.CustomerPhone == phone)
                    .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id);
            else
                query = code.Length == 6 ? query.Where(o => o.Id.EndsWith(code)) : query.Where(o => o.Id == code);

            var matches = await query.Select(o => o.Status).Take(byPhone ? 1 : 2).ToListAsync();
            if (matches.Count == 1)
            {
                ViewData["LookupFailed"] = false;
                var title = byPhone ? "Đơn gần nhất" : $"Đơn #{code[^6..].ToUpperInvariant()}";
                ViewData["LookupResult"] = $"{title} · {matches[0].Label()}";
            }
            else if (matches.Count > 1)
                ViewData["LookupError"] = "Mã ngắn trùng nhiều đơn. Hãy nhập mã đầy đủ hoặc số điện thoại người nhận.";
        }
        return Index();
    }

    public IActionResult Index(int page = 1)
    {
        var owner = OrderOwner.From(HttpContext);
        var result = orders.GetByOwner(owner, page);
        var history = result.Orders;
        var ids = history.SelectMany(o => o.Items).Select(i => i.ItemId).Distinct().ToList();
        ViewData["Images"] = database.MenuItems.Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.ImageUrl }).ToDictionary(m => m.Id, m => MenuImages.Thumbnail(environment, Url, m.ImageUrl));
        ViewData["OrderCount"] = result.Total;
        ViewData["OrderPage"] = result.Page;
        ViewData["OrderPageCount"] = result.PageCount;
        var deliveredIds = owner.AccountId.HasValue
            ? history.Where(order => order.Status == OrderStatus.Delivered)
                .SelectMany(order => order.Items).Select(item => item.ItemId).Distinct().ToList()
            : new List<string>();
        ViewData["ReviewableItems"] = deliveredIds.Count == 0 ? new HashSet<string>() : database.MenuItems.AsNoTracking()
            .Where(item => deliveredIds.Contains(item.Id)).Select(item => item.Id).ToHashSet();
        ViewData["OwnReviews"] = deliveredIds.Count == 0 ? new Dictionary<string, MenuReview>() : database.MenuReviews.AsNoTracking()
            .Where(review => review.CustomerAccountId == owner.AccountId && deliveredIds.Contains(review.MenuItemId))
            .ToDictionary(review => review.MenuItemId);
        return View("Index", history);
    }

    [HttpGet]
    public IActionResult Payment(string id, int page = 1)
    {
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        if (order == null || order.PaymentMethod != "transfer") return NotFound();
        if (!bankTransfer.CanDisplayPayment(environment) || order.CancellationPending || order.BankTransferDemo || order.TransferReportedAtUtc.HasValue || !order.AwaitsTransfer || order.DeadlineUtc <= DateTime.UtcNow)
            return RedirectToAction(nameof(Index), null, new { page }, $"order-{id}");
        ViewData["PaymentOrder"] = order;
        ViewData["OrderPage"] = Math.Max(1, page);
        return View(order);
    }

    [HttpGet]
    public IActionResult PaymentStatuses([FromQuery] string[] ids)
    {
        if (ids.Length is < 1 or > OrderRepository.HistoryPageSize ||
            ids.Any(id => !Guid.TryParseExact(id, "N", out _))) return BadRequest();
        return Json(orders.WaitingIds(OrderOwner.From(HttpContext), ids));
    }

    [HttpGet]
    public IActionResult PaymentStatus(string id)
    {
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        return order?.PaymentMethod == "transfer" ? Json(new { awaiting = order.AwaitsTransfer && !order.CancellationPending && !order.TransferReportedAtUtc.HasValue, expired = order.DeadlineUtc <= DateTime.UtcNow }) : NotFound();
    }

    [HttpGet]
    public IActionResult TransferQr(string id)
    {
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        if (!bankTransfer.CanDisplayPayment(environment) || order is not { BankTransferDemo: false, CancellationPending: false, AwaitsTransfer: true, TransferReportedAtUtc: null } || order.DeadlineUtc <= DateTime.UtcNow
            || BankQrReader.PaymentPayload(order) is not string payload) return NotFound();
        return File(PngByteQRCodeHelper.GetQRCode(payload, QRCodeGenerator.ECCLevel.M, 6), "image/png");
    }

    [HttpPost]
    public IActionResult Reorder(string id)
    {
        if (!database.OnlineSettings.Find(1)!.TakingOrders)
        {
            TempData["Error"] = "Quán đang tạm ngừng nhận đơn.";
            return RedirectToAction(nameof(Index));
        }
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        if (order == null)
            return NotFound();
        if (!order.CanReorder)
        {
            TempData["Error"] = "Chỉ có thể đặt lại đơn đã hủy hoặc đã giao hàng.";
            return RedirectToAction(nameof(Index));
        }

        var ids = order.Items.Select(line => line.ItemId).Distinct().ToList();
        var menu = database.MenuItems.AsNoTracking().Where(item => ids.Contains(item.Id))
            .ToDictionary(item => item.Id);
        var cartItems = cart.GetItems();
        var added = 0;
        var accepted = new List<string>();
        var unavailable = new Dictionary<string, long>();
        void Missing(string name, int quantity) =>
            unavailable[name] = unavailable.GetValueOrDefault(name) + quantity;
        foreach (var line in order.Items)
        {
            var label = string.IsNullOrWhiteSpace(line.Size) ? line.Name : $"{line.Name} ({line.Size})";
            if (!menu.TryGetValue(line.ItemId, out var item) || !item.IsAvailable)
            {
                Missing(label, line.Quantity);
                continue;
            }

            if (item.GetUnitPrice(line.Size) is not int price)
            {
                Missing(label, line.Quantity);
                continue;
            }

            var newLine = new CartItem
            {
                ItemId = item.Id,
                Name = item.Name,
                Price = price,
                Size = line.Size,
                Note = line.Note,
                Sugar = item.HasDrinkOptions ? line.Sugar : null,
                Ice = item.HasDrinkOptions ? line.Ice : null,
                ImageUrl = item.ImageUrl
            };
            var existing = cartItems.Find(entry => entry.Key == newLine.Key);
            if (existing == null && cartItems.Count >= CartService.MaxLines)
            {
                Missing(label, line.Quantity);
                continue;
            }
            var quantityInCart = cartItems.Where(entry => entry.ItemId == item.Id).Sum(entry => entry.Quantity);
            var stockRoom = item.StockQuantity.HasValue ? item.StockQuantity.Value - quantityInCart : line.Quantity;
            var quantity = Math.Min(line.Quantity, Math.Min(stockRoom, 99 - (existing?.Quantity ?? 0)));
            if (quantity < line.Quantity)
                Missing(label, line.Quantity - Math.Max(0, quantity));
            if (quantity <= 0)
                continue;

            if (existing == null)
            {
                newLine.Quantity = quantity;
                cartItems.Add(newLine);
            }
            else
            {
                existing.Quantity += quantity;
                existing.Name = newLine.Name;
                existing.Price = newLine.Price;
                existing.ImageUrl = newLine.ImageUrl;
            }
            accepted.Add($"{label} × {quantity}");
            added += quantity;
        }

        if (unavailable.Count > 0)
            TempData["Error"] = $"Không thể thêm đủ số lượng đã đặt cho: {string.Join(", ", unavailable.Select(pair => $"{pair.Key} (thiếu {pair.Value} phần)"))}.";
        if (added == 0)
        {
            TempData["Error"] ??= "Đơn này không có món khả dụng để đặt lại.";
            return RedirectToAction(nameof(Index));
        }

        cart.Save(cartItems);
        TempData["Success"] = $"Đã thêm {added} phần theo giá hiện tại. {string.Join(", ", accepted)}. Vui lòng kiểm tra lại ghi chú, đặc biệt nếu bạn có dị ứng.";
        return RedirectToAction("Index", "Cart");
    }

    [HttpPost]
    public IActionResult ReportTransfer(string id, int page = 1)
    {
        if (orders.ReportTransfer(id, OrderOwner.From(HttpContext)))
            TempData["Success"] = "Đã báo cho quán. Vui lòng chờ đối chiếu và không chuyển lại.";
        else
            TempData["Error"] = "Không thể gửi lại thông báo. Vui lòng kiểm tra trạng thái đơn.";
        return RedirectToAction(nameof(Index), null, new { page }, $"order-{id}");
    }

    [HttpPost]
    public IActionResult Cancel(string id, int page = 1, bool requestApproval = false)
    {
        var result = orders.Cancel(id, OrderOwner.From(HttpContext), requestApproval);
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = "Đã hủy đơn hàng thành công.";
        else if (result == OrderStatusUpdateResult.Requested)
            TempData["Success"] = "Đã gửi yêu cầu hủy. Đơn vẫn có hiệu lực đến khi quán duyệt.";
        else
            TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
                ? "Chưa thể hủy đơn vì tồn kho đã đạt giới hạn. Vui lòng liên hệ cửa hàng."
                : "Không thể hủy đơn hàng này.";

        return RedirectToAction(nameof(Index), new { page });
    }
}
