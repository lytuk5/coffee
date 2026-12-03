using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

public class CartController : Controller
{
    private readonly CartService _cart;
    private readonly OrderRepository _orders;
    private readonly CafeDbContext _database;

    public CartController(CartService cart, OrderRepository orders, CafeDbContext database)
    {
        _cart = cart;
        _orders = orders;
        _database = database;
    }

    // GET /Cart
    public IActionResult Index()
    {
        var items = _cart.GetItems();
        ViewData["CartStock"] = GetCartStock(items);
        return View(items);
    }

    // POST /Cart/Add
    [HttpPost]
    public IActionResult Add(string itemId, string? size, int quantity, string? note, bool buyNow, string? returnUrl)
    {
        var item = _database.MenuItems.AsNoTracking().SingleOrDefault(item => item.Id == itemId);
        if (item == null || !item.IsAvailable)
        {
            TempData["Error"] = "Món này hiện không thể đặt.";
            return RedirectBack(returnUrl);
        }

        // Xác định giá theo size (nếu món có size)
        var price = item.Price;
        string? sizeLabel = null;
        if (item.HasSizes)
        {
            var chosen = item.Sizes.FirstOrDefault(s => s.Label == size);
            if (chosen == null)
            {
                TempData["Error"] = "Size đã chọn hiện không còn bán.";
                return RedirectBack(returnUrl);
            }
            price = chosen.Price;
            sizeLabel = chosen.Label;
        }

        if (!item.HasSizes && size != "M")
        {
            TempData["Error"] = "Vui lòng chọn size M trước khi đặt món.";
            return RedirectBack(returnUrl);
        }

        if (note?.Length > 200)
        {
            TempData["Error"] = "Ghi chú món tối đa 200 ký tự.";
            return RedirectBack(returnUrl);
        }

        if (!ModelState.IsValid || quantity is < 1 or > 99)
        {
            TempData["Error"] = "Số lượng phải là số nguyên từ 1 đến 99.";
            return RedirectBack(returnUrl);
        }

        if (!_cart.TryAdd(new CartItem
        {
            ItemId = item.Id,
            Name = item.Name,
            Price = item.SalePrice(price),
            ImageUrl = item.ImageUrl,
            Note = note?.Trim() ?? "",
            Size = sizeLabel,
            Quantity = quantity
        }, item.StockQuantity))
        {
            TempData["Error"] = "Không thể thêm số lượng đã chọn. Vui lòng kiểm tra tồn kho và giới hạn 99 phần mỗi dòng trong giỏ.";
            return RedirectBack(returnUrl);
        }

        if (buyNow) return RedirectToAction(nameof(Checkout));

        var sizeText = sizeLabel != null ? $" ({sizeLabel})" : "";
        TempData["Success"] = $"Đã thêm {quantity} {item.Name}{sizeText} vào giỏ hàng";
        return RedirectBack(returnUrl);
    }

    // POST /Cart/Update
    [HttpPost]
    public IActionResult Update(string key, int delta)
    {
        if (delta > 0)
        {
            var items = _cart.GetItems();
            var line = items.Find(item => item.Key == key);
            if (line != null && GetCartStock(items)[line.ItemId] is int stock &&
                items.Where(item => item.ItemId == line.ItemId).Sum(item => item.Quantity) >= stock)
            {
                TempData["Error"] = $"Món {line.Name} không còn đủ hàng để tăng số lượng.";
                return RedirectToAction(nameof(Index));
            }
        }
        _cart.ChangeQuantity(key, Math.Clamp(delta, -1, 1));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult ReduceToStock(string key)
    {
        var items = _cart.GetItems();
        var line = items.Find(item => item.Key == key);
        if (line != null && GetCartStock(items)[line.ItemId] is int stock)
        {
            var requested = items.Where(item => item.ItemId == line.ItemId).Sum(item => item.Quantity);
            if (requested > stock)
                _cart.ChangeQuantity(key, -Math.Min(line.Quantity, requested - stock));
        }

        return RedirectToAction(nameof(Index));
    }

    // POST /Cart/Remove
    [HttpPost]
    public IActionResult Remove(string key)
    {
        _cart.Remove(key);
        return RedirectToAction(nameof(Index));
    }

    // GET /Cart/Checkout
    [Authorize(Roles = "Customer")]
    [HttpGet]
    public IActionResult Checkout()
    {
        var items = _cart.GetItems();
        if (items.Count == 0) return RedirectToAction(nameof(Index));

        if (!RefreshCart(items, out var pricesChanged, out var subtotal))
            return RedirectToAction(nameof(Index));

        if (pricesChanged)
            TempData["Error"] = "Giá món đã thay đổi. Vui lòng kiểm tra tổng tiền trước khi đặt hàng.";

        return View(BuildCheckoutModel(new CheckoutViewModel(), items, subtotal));
    }

    // POST /Cart/Checkout
    [Authorize(Roles = "Customer")]
    [HttpPost]
    public IActionResult Checkout(CheckoutViewModel model, [FromServices] BankTransfer bankTransfer)
    {
        var customerId = CustomerIdentity.GetId(User);
        if (model.CheckoutToken == Guid.Empty)
            return RedirectToAction(nameof(Checkout));

        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{customerId:N}:{model.CheckoutToken:N}"));
        var orderId = Convert.ToHexStringLower(hash.AsSpan(0, 16));
        if (_orders.Exists(orderId, customerId))
            return RedirectToAction("Index", "Orders");

        var items = _cart.GetItems();
        if (items.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng của bạn đang trống.";
            return RedirectToAction(nameof(Index));
        }

        var cartChanged = _cart.GetVersion() != model.CheckoutToken;
        if (!RefreshCart(items, out var pricesChanged, out var subtotal))
            return RedirectToAction(nameof(Index));

        if (cartChanged)
            ModelState.AddModelError("", "Giỏ hàng đã thay đổi. Vui lòng kiểm tra món và tổng tiền rồi xác nhận lại.");
        else if (pricesChanged)
            ModelState.AddModelError("", "Giá món đã thay đổi. Vui lòng kiểm tra tổng tiền và xác nhận lại.");

        if (model.PaymentMethod != "cash" && (model.PaymentMethod != "transfer" || !bankTransfer.IsAvailable))
            ModelState.AddModelError("", "Phương thức thanh toán này hiện không khả dụng. Vui lòng chọn lại.");

        if (!ModelState.IsValid)
            return View(BuildCheckoutModel(model, items, subtotal));

        var utcNow = DateTime.UtcNow;
        var order = new Order
        {
            Id = orderId,
            CustomerAccountId = customerId,
            CustomerName = model.RecipientName.Trim(),
            CustomerPhone = model.RecipientPhone.Trim(),
            DeliveryAddress = model.Address.Trim(),
            Items = items.Select(i => new OrderItem
            {
                ItemId = i.ItemId,
                Name = i.Name,
                Price = i.Price,
                Quantity = i.Quantity,
                Note = i.Note,
                Size = i.Size
            }).ToList(),
            TotalAmount = subtotal,
            Note = model.Note?.Trim() ?? "",
            PaymentMethod = model.PaymentMethod == "transfer" ? "transfer" : "cash",
            Status = OrderStatus.Pending,
            CreatedAtUtc = utcNow,
            CreatedAt = utcNow.AddHours(7),
            UpdatedAt = utcNow.AddHours(7)
        };

        var (unavailableItem, discountChanged, menuChanged) = _orders.Add(order, model.QuotedLoyaltyPercent);
        if (discountChanged)
        {
            ModelState.AddModelError("", "Ưu đãi đã thay đổi. Vui lòng kiểm tra tổng tiền và xác nhận lại.");
            return View(BuildCheckoutModel(model, items, subtotal));
        }
        if (menuChanged)
        {
            if (!RefreshCart(items, out _, out subtotal))
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError("", "Giá món đã thay đổi. Vui lòng kiểm tra tổng tiền và xác nhận lại.");
            return View(BuildCheckoutModel(model, items, subtotal));
        }
        if (unavailableItem != null)
        {
            TempData["Error"] = $"Món {unavailableItem} đã hết hàng hoặc không đủ số lượng. Vui lòng kiểm tra lại giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }
        _cart.Clear();

        TempData["Success"] = "Đặt hàng thành công!";
        return RedirectToAction("Index", "Orders");
    }

    private bool RefreshCart(List<CartItem> items, out bool pricesChanged, out int subtotal)
    {
        pricesChanged = false;
        subtotal = 0;
        var ids = items.Select(item => item.ItemId).Distinct().ToList();
        var menu = _database.MenuItems.AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .ToDictionary(item => item.Id);

        foreach (var group in items.GroupBy(item => item.ItemId))
        {
            if (menu.TryGetValue(group.Key, out var item) && item.IsAvailable &&
                item.StockQuantity is int stock && group.Sum(line => line.Quantity) > stock)
            {
                TempData["Error"] = $"Món {item.Name} chỉ còn {stock} phần. Vui lòng giảm số lượng trong giỏ hàng.";
                return false;
            }
        }

        foreach (var item in items)
        {
            if (!menu.TryGetValue(item.ItemId, out var current) || !current.IsAvailable)
            {
                TempData["Error"] = $"Món {item.Name} hiện không thể đặt. Vui lòng xóa món khỏi giỏ.";
                return false;
            }

            if (current.GetUnitPrice(item.Size) is not int salePrice)
            {
                TempData["Error"] = $"Kích cỡ của món {item.Name} đã thay đổi. Vui lòng chọn lại món.";
                return false;
            }

            pricesChanged |= item.Price != salePrice;
            item.Price = salePrice;
            item.Name = current.Name;
        }

        _cart.Save(items);
        var total = items.Sum(item => item.LineTotal);
        if (total > int.MaxValue)
        {
            TempData["Error"] = "Tạm tính vượt giới hạn cho một đơn hàng. Vui lòng giảm số lượng trong giỏ.";
            return false;
        }

        subtotal = (int)total;
        return true;
    }

    private Dictionary<string, int?> GetCartStock(List<CartItem> items)
    {
        var ids = items.Select(item => item.ItemId).Distinct().ToList();
        var stock = _database.MenuItems.Where(item => ids.Contains(item.Id))
            .Select(item => new { item.Id, Available = item.IsPaused || item.IsSoldOut ? 0 : item.StockQuantity })
            .ToDictionary(item => item.Id, item => item.Available);
        return ids.ToDictionary(id => id, id => stock.TryGetValue(id, out var available) ? available : 0);
    }

    private CheckoutViewModel BuildCheckoutModel(CheckoutViewModel model, List<CartItem> items, int subtotal)
    {
        ViewData["CartStock"] = GetCartStock(items);
        model.Items = items;
        model.CheckoutToken = _cart.GetVersion();
        ModelState.Remove(nameof(model.CheckoutToken));
        model.QuotedLoyaltyPercent = _orders.GetLoyaltyOffer(CustomerIdentity.GetId(User)).DiscountPercent;
        ModelState.Remove(nameof(model.QuotedLoyaltyPercent));
        model.LoyaltyDiscountAmount = Order.CalculateLoyaltyDiscount(subtotal, model.QuotedLoyaltyPercent);
        model.Total = subtotal - model.LoyaltyDiscountAmount;
        return model;
    }

    private IActionResult RedirectBack(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Menu");
}
