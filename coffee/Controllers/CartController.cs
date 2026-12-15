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
    private readonly BankTransfer _bankTransfer;
    private readonly IHostEnvironment _environment;

    public CartController(CartService cart, OrderRepository orders, CafeDbContext database,
        BankTransfer bankTransfer, IHostEnvironment environment)
    {
        _cart = cart;
        _orders = orders;
        _database = database;
        _bankTransfer = bankTransfer;
        _environment = environment;
    }

    // GET /Cart
    public IActionResult Index()
    {
        var items = _cart.GetItems();
        PrepareCart(items);
        ViewData["UpdateError"] = TempData["Error"];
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

    private bool InlineCart => Request.Headers["X-Cart-Update"] == "1";

    private IActionResult CartResponse()
    {
        if (!InlineCart) return RedirectToAction(nameof(Index));
        var items = _cart.GetItems();
        PrepareCart(items);
        return PartialView("_CartContents", items);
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
                return CartResponse();
            }
        }
        _cart.ChangeQuantity(key, Math.Clamp(delta, -1, 1));
        return CartResponse();
    }

    [HttpPost]
    public IActionResult SetQuantity(string key, int quantity)
    {
        if (!ModelState.IsValid || quantity is < 1 or > 99)
        {
            TempData["Error"] = "Số lượng phải là số nguyên từ 1 đến 99.";
            return CartResponse();
        }

        var items = _cart.GetItems();
        var line = items.Find(item => item.Key == key);
        if (line is null)
            return CartResponse();

        var otherQuantity = items.Where(item => item.ItemId == line.ItemId).Sum(item => item.Quantity) - line.Quantity;
        if (quantity > line.Quantity && GetCartStock(items)[line.ItemId] is int stock && otherQuantity + quantity > stock)
        {
            TempData["Error"] = $"Món {line.Name} không còn đủ hàng để tăng số lượng.";
            return CartResponse();
        }

        line.Quantity = quantity;
        _cart.Save(items);
        return CartResponse();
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

        return CartResponse();
    }

    // POST /Cart/Remove
    [HttpPost]
    public IActionResult Remove(string key)
    {
        _cart.Remove(key);
        return CartResponse();
    }

    // GET /Cart/Checkout
    [HttpGet]
    public IActionResult Checkout()
    {
        var items = _cart.GetItems();
        if (items.Count == 0) return RedirectToAction(nameof(Index));

        if (!RefreshCart(items, out var pricesChanged, out var subtotal))
            return RedirectToAction(nameof(Index));

        if (pricesChanged)
            ModelState.AddModelError("", "Giá món đã thay đổi. Vui lòng kiểm tra tổng tiền trước khi đặt hàng.");

        if (OrderOwner.From(HttpContext).IsEmpty)
            OrderOwner.SetGuestCookie(HttpContext);

        var model = new CheckoutViewModel();
        if (OrderOwner.From(HttpContext).AccountId is Guid id)
            model.RecipientPhone = _database.CustomerAccounts.Where(c => c.Id == id)
                .Select(c => c.PhoneNumber).SingleOrDefault() ?? "";
        return View(BuildCheckoutModel(model, items, subtotal));
    }

    // POST /Cart/Checkout
    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("checkout")]
    public IActionResult Checkout(CheckoutViewModel model)
    {
        var owner = OrderOwner.From(HttpContext);
        if (owner.IsEmpty || model.CheckoutToken == Guid.Empty)
            return RedirectToAction(nameof(Checkout));

        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{owner.CheckoutKey}:{model.CheckoutToken:N}"));
        var orderId = Convert.ToHexStringLower(hash.AsSpan(0, 16));
        if (_orders.Exists(orderId, owner))
            return OrderHistory(orderId);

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

        var bankTransfer = _bankTransfer.ForCheckout(_database, _environment);
        var isTransfer = model.PaymentMethod == "transfer";
        if (model.PaymentMethod != "cash" && (!isTransfer || !bankTransfer.IsAvailable))
            ModelState.AddModelError("", "Phương thức thanh toán này hiện không khả dụng. Vui lòng chọn lại.");
        else if (isTransfer && model.QuotedLoyaltyPercent is >= 0 and <= 100 &&
                 subtotal == Order.CalculateLoyaltyDiscount(subtotal, model.QuotedLoyaltyPercent))
            ModelState.AddModelError("", "Đơn không có số tiền cần chuyển. Vui lòng chọn thanh toán khi nhận hàng.");

        Guid? assistedCustomer = null;
        if (!string.IsNullOrWhiteSpace(model.PointsUserName))
        {
            if (!User.IsInRole("Admin")) return Forbid();
            var normalized = model.PointsUserName.Trim().ToUpperInvariant();
            assistedCustomer = _database.CustomerAccounts.Where(c => c.NormalizedUserName == normalized)
                .Select(c => (Guid?)c.Id).SingleOrDefault();
            if (assistedCustomer == null)
                ModelState.AddModelError(nameof(model.PointsUserName), "Không tìm thấy khách hàng. Kiểm tra tên đăng nhập hoặc để trống.");
        }

        if (!ModelState.IsValid)
            return View(BuildCheckoutModel(model, items, subtotal));

        var utcNow = DateTime.UtcNow;
        var order = new Order
        {
            Id = orderId,
            CustomerAccountId = owner.AccountId,
            AssistedCustomerId = assistedCustomer,
            CustomerKey = owner.GuestKey ?? "",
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
            PaymentMethod = model.PaymentMethod,
            BankTransferRecipient = isTransfer
                ? $"{bankTransfer.BankName} · {bankTransfer.AccountNumber} · {bankTransfer.AccountName}"
                : null,
            BankTransferAccountNumber = isTransfer ? bankTransfer.AccountNumber.Trim() : null,
            BankTransferBankCode = isTransfer && bankTransfer.BankCode.Length != 0 ? bankTransfer.BankCode : null,
            BankTransferDemo = isTransfer && bankTransfer.Demo,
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
        if (owner.GuestKey is not null)
            OrderOwner.SetGuestCookie(HttpContext, owner.GuestKey);

        TempData["Success"] = "Đặt hàng thành công!";
        return isTransfer ? RedirectToAction("Payment", "Orders", new { id = orderId }) : OrderHistory(orderId);
    }

    private RedirectToActionResult OrderHistory(string orderId) =>
        RedirectToAction("Index", "Orders", null, $"order-{orderId}");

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

    private void PrepareCart(List<CartItem> items)
    {
        ViewData["CartStock"] = GetCartStock(items);
        if (items.Count > 0 && OrderOwner.From(HttpContext).AccountId is Guid customer)
            ViewData["CartPercent"] = _orders.GetLoyaltyOffer(customer).DiscountPercent;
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
        model.QuotedLoyaltyPercent = subtotal > 0 ? _orders.GetLoyaltyOffer(OrderOwner.From(HttpContext).AccountId).DiscountPercent : 0;
        ViewData["CartPercent"] = model.QuotedLoyaltyPercent;
        ModelState.Remove(nameof(model.QuotedLoyaltyPercent));
        model.LoyaltyDiscountAmount = Order.CalculateLoyaltyDiscount(subtotal, model.QuotedLoyaltyPercent);
        model.Total = subtotal - model.LoyaltyDiscountAmount;
        var transfer = _bankTransfer.ForCheckout(_database, _environment);
        model.TransferAvailable = transfer.IsAvailable && model.Total > 0;
        if (!model.TransferAvailable && model.PaymentMethod == "transfer")
        {
            model.PaymentMethod = "cash";
            ModelState.Remove(nameof(model.PaymentMethod));
        }
        model.HasQr = transfer.Demo || !string.IsNullOrWhiteSpace(transfer.BankCode);
        model.TransferDemo = transfer.Demo;
        return model;
    }

    private IActionResult RedirectBack(string? returnUrl) =>
        InlineCart ? Json(new { count = _cart.Count, error = TempData["Error"], success = TempData["Success"] }) :
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Menu");
}
