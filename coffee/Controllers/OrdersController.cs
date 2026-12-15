using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace CafeDuaHau.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdersController(OrderRepository orders, CafeDbContext database, CartService cart, IWebHostEnvironment environment) : Controller
{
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
        return View(history);
    }

    [HttpGet]
    public IActionResult Payment(string id, int page = 1)
    {
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        if (order == null || order.PaymentMethod != "transfer") return NotFound();
        if (!order.AwaitsTransfer || order.DeadlineUtc <= DateTime.UtcNow)
            return RedirectToAction(nameof(Index), null, new { page }, $"order-{id}");
        ViewData["PaymentOrder"] = order;
        ViewData["OrderPage"] = Math.Max(1, page);
        return View(order);
    }

    [HttpGet]
    public IActionResult PaymentStatus(string id)
    {
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        return order?.PaymentMethod == "transfer" ? Json(new { awaiting = order.AwaitsTransfer, expired = order.DeadlineUtc <= DateTime.UtcNow }) : NotFound();
    }

    [HttpGet]
    public IActionResult TransferQr(string id)
    {
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        if (order is not { BankTransferDemo: false, AwaitsTransfer: true } || order.DeadlineUtc <= DateTime.UtcNow
            || BankQrReader.PaymentPayload(order) is not string payload) return NotFound();
        return File(PngByteQRCodeHelper.GetQRCode(payload, QRCodeGenerator.ECCLevel.M, 6), "image/png");
    }

    [HttpGet]
    public IActionResult DemoQr(string id)
    {
        var order = orders.Find(id, OrderOwner.From(HttpContext));
        if (order is not { BankTransferDemo: true, AwaitsTransfer: true } || order.DeadlineUtc <= DateTime.UtcNow)
            return NotFound();

        var content = $"DUA HAU COFFEE DEMO | TK {order.BankTransferAccountNumber} | {order.TotalAmount} VND | {order.BankTransferReference}";
        return File(PngByteQRCodeHelper.GetQRCode(content, QRCodeGenerator.ECCLevel.M, 6), "image/png");
    }

    [HttpPost]
    public IActionResult Reorder(string id)
    {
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
        var unavailable = new HashSet<string>();
        foreach (var line in order.Items)
        {
            if (!menu.TryGetValue(line.ItemId, out var item) || !item.IsAvailable)
            {
                unavailable.Add(line.Name);
                continue;
            }

            if (item.GetUnitPrice(line.Size) is not int price)
            {
                unavailable.Add(line.Name);
                continue;
            }

            var newLine = new CartItem
            {
                ItemId = item.Id,
                Name = item.Name,
                Price = price,
                Size = line.Size,
                Note = line.Note,
                ImageUrl = item.ImageUrl
            };
            var existing = cartItems.Find(entry => entry.Key == newLine.Key);
            var quantityInCart = cartItems.Where(entry => entry.ItemId == item.Id).Sum(entry => entry.Quantity);
            var stockRoom = item.StockQuantity.HasValue ? item.StockQuantity.Value - quantityInCart : line.Quantity;
            var quantity = Math.Min(line.Quantity, Math.Min(stockRoom, 99 - (existing?.Quantity ?? 0)));
            if (quantity < line.Quantity)
                unavailable.Add(line.Name);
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
            added += quantity;
        }

        if (unavailable.Count > 0)
            TempData["Error"] = $"Không thể thêm đủ số lượng đã đặt cho: {string.Join(", ", unavailable)}.";
        if (added == 0)
        {
            TempData["Error"] ??= "Đơn này không có món khả dụng để đặt lại.";
            return RedirectToAction(nameof(Index));
        }

        cart.Save(cartItems);
        TempData["Success"] = $"Đã thêm {added} phần vào giỏ hàng theo giá hiện tại.";
        return RedirectToAction("Index", "Cart");
    }

    [HttpPost]
    public IActionResult Cancel(string id, int page = 1)
    {
        var result = orders.Cancel(id, OrderOwner.From(HttpContext));
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = "Đã hủy đơn hàng thành công.";
        else
            TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
                ? "Chưa thể hủy đơn vì tồn kho đã đạt giới hạn. Vui lòng liên hệ cửa hàng."
                : "Không thể hủy đơn hàng này.";

        return RedirectToAction(nameof(Index), new { page });
    }
}
