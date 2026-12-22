using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using CafeDuaHau.Hubs;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

public partial class CartController(CartService cart, OrderRepository orders, CafeDbContext database,
    DeliveryRoutes routes, AddressLookup lookup, IHubContext<CafeChatHub> hub, ILogger<CartController> logger, BankTransfer transferSettings, IHostEnvironment environment) : Controller
{
    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ViewScope() => Json(new { scope = CustomerIdentity.ViewScope(User) });

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Summary()
    {
        var (count, total) = cart.GetSummary();
        return Json(new { count, total, revision = count > 0 ? cart.GetVersion() : Guid.Empty });
    }

    [HttpPost]
    public IActionResult NewGuestVisit()
    {
        if (User.Identity?.IsAuthenticated == true) return Forbid();
        cart.ClearSessionCart();
        HttpContext.Session.Remove(OrderOwner.GuestSessionKey);
        HttpContext.Session.Remove(GuestVisit.ChatKey);
        return NoContent();
    }

    // GET /Cart
    public IActionResult Index()
    {
        var items = cart.GetItems();
        PrepareCart(items);
        ViewData["UpdateError"] = TempData["Error"];
        return View(items);
    }

    // POST /Cart/Add
    [HttpPost]
    public IActionResult Add(string itemId, string? size, int quantity, string? note, bool buyNow, string? returnUrl,
        int? sugar, int? ice)
    {
        if (!database.OnlineSettings.Find(1)!.TakingOrders)
        {
            TempData["Error"] = "Quán đang tạm ngừng nhận đơn.";
            return RedirectBack(returnUrl);
        }
        var item = database.MenuItems.AsNoTracking().SingleOrDefault(item => item.Id == itemId);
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

        if (!item.HasDrinkOptions) sugar = ice = null;
        var unitPrice = item.SalePrice(price);
        if (sugar is not (null or 0 or 25 or 50 or 75 or 100) || ice is not (null or 0 or 25 or 50 or 75 or 100))
        {
            TempData["Error"] = "Tùy chọn món không hợp lệ hoặc đã ngừng bán.";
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

        if (!cart.TryAdd(new CartItem
        {
            ItemId = item.Id,
            Name = item.Name,
            Price = unitPrice,
            Ice = ice,
            Sugar = sugar,
            ImageUrl = item.ImageUrl,
            Note = note?.Trim() ?? "",
            Size = sizeLabel,
            Quantity = quantity
        }, item.StockQuantity))
        {
            TempData["Error"] = "Không thể thêm số lượng đã chọn. Vui lòng kiểm tra tồn kho và giới hạn 50 dòng, 99 phần mỗi dòng trong giỏ.";
            return RedirectBack(returnUrl);
        }

        if (buyNow) return RedirectToAction(nameof(Checkout));

        var sizeText = sizeLabel != null ? $" ({sizeLabel})" : "";
        TempData["Success"] = $"Đã thêm {quantity} {item.Name}{sizeText} vào giỏ hàng";
        return RedirectBack(returnUrl);
    }

    private bool InlineCart => Request.Headers["X-Cart-Update"] == "1";

    private IActionResult CartResponse(List<CartItem>? items = null)
    {
        if (!InlineCart) return RedirectToAction(nameof(Index));
        ViewData["UpdateError"] = TempData["Error"];
        items ??= cart.GetItems();
        PrepareCart(items);
        return PartialView("_CartContents", items);
    }

    // POST /Cart/Update
    [HttpPost]
    public IActionResult Update(string key, int delta, Guid revision) =>
        UpdateLine(key, revision, delta: Math.Clamp(delta, -1, 1));

    [HttpPost]
    public IActionResult SetQuantity(string key, int quantity, Guid revision, int? expectedQuantity = null)
    {
        if (ModelState.IsValid && quantity is >= 1 and <= 99)
            return UpdateLine(key, revision, quantity: quantity, expectedQuantity: expectedQuantity);

        TempData["Error"] = "Số lượng phải là số nguyên từ 1 đến 99.";
        return CartResponse();
    }

    private IActionResult StaleCart(List<CartItem> items)
    {
        TempData["Error"] = "Giỏ hàng đã thay đổi trên thiết bị hoặc tab khác. Vui lòng kiểm tra lại trước khi sửa.";
        return CartResponse(items);
    }

    private IActionResult UpdateLine(string key, Guid revision, int delta = 0, int? quantity = null, int? expectedQuantity = null)
    {
        var items = cart.GetItems();
        var line = items.Find(item => item.Key == key);
        if ((delta < 0 || quantity.HasValue) && (revision == Guid.Empty || revision != cart.GetVersion()))
            return StaleCart(items);
        if (expectedQuantity.HasValue && line?.Quantity != expectedQuantity.Value)
        {
            TempData["Error"] = "Số lượng đã thay đổi ở tab khác. Vui lòng kiểm tra giỏ trước khi sửa lại.";
            return CartResponse(items);
        }
        if (line is null) return CartResponse(items);

        var next = quantity ?? (line.Quantity + delta);
        if (next > line.Quantity && GetCartStock(items)[line.ItemId] is int stock &&
            QuantityInCart(items, line) + (next - line.Quantity) > stock)
        {
            TempData["Error"] = $"Món {line.Name} không còn đủ hàng để tăng số lượng.";
            return CartResponse(items);
        }

        return SaveQuantity(items, line, next);
    }

    private IActionResult SaveQuantity(List<CartItem> items, CartItem line, int next)
    {
        line.Quantity = Math.Min(99, next);
        if (line.Quantity <= 0) items.Remove(line);
        cart.Save(items);
        return CartResponse(items);
    }

    private static int QuantityInCart(List<CartItem> items, CartItem line) =>
        items.Where(item => item.ItemId == line.ItemId).Sum(item => item.Quantity);

    [HttpPost]
    public IActionResult ReduceToStock(string key, Guid revision)
    {
        var items = cart.GetItems();
        var line = items.Find(item => item.Key == key);
        if (revision == Guid.Empty || cart.GetVersion() != revision) return StaleCart(items);
        if (line != null && GetCartStock(items)[line.ItemId] is int stock)
        {
            var excess = QuantityInCart(items, line) - stock;
            if (excess > 0) return SaveQuantity(items, line, line.Quantity - excess);
        }

        return CartResponse(items);
    }

    // POST /Cart/Remove
    [HttpPost]
    public IActionResult Remove(string key, Guid revision)
    {
        var items = cart.GetItems();
        if (revision == Guid.Empty || cart.GetVersion() != revision)
            return StaleCart(items);
        items.RemoveAll(item => item.Key == key);
        cart.Save(items);
        return CartResponse();
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Availability()
    {
        var settings = database.OnlineSettings.Find(1)!;
        return Json(new { open = settings.TakingOrders, settings.Revision, scope = CustomerIdentity.ViewScope(User) });
    }

    // GET /Cart/Checkout
    [HttpGet]
    public IActionResult Checkout()
    {
        if (!database.OnlineSettings.Find(1)!.TakingOrders) return RedirectToAction(nameof(Index));
        var items = cart.GetItems();
        if (items.Count == 0) return RedirectToAction(nameof(Index));

        if (!RefreshCart(items, out var pricesChanged, out var subtotal))
            return RedirectToAction(nameof(Index));

        if (pricesChanged)
            ModelState.AddModelError("", "Tên hoặc giá món đã thay đổi. Vui lòng kiểm tra tổng tiền trước khi đặt hàng.");

        if (OrderOwner.From(HttpContext).IsEmpty)
            OrderOwner.RememberOwner(HttpContext);

        var model = new CheckoutViewModel();
        model.Addresses = Addresses();
        var preferred = model.Addresses.FirstOrDefault(a => a.IsDefault);
        if (preferred != null)
        {
            model.Address = preferred.Address;
            model.DeliveryPin = preferred.DeliveryPin;
        }
        if (OrderOwner.From(HttpContext).AccountId is Guid id)
            model.RecipientPhone = database.CustomerAccounts.Where(c => c.Id == id)
                .Select(c => c.PhoneNumber).SingleOrDefault() ?? "";
        return View(BuildCheckoutModel(model, items, subtotal));
    }

    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("shipping")]
    public async Task<IActionResult> Shipping(string? address, Guid checkoutToken, [FromServices] IMemoryCache cache,
        [FromServices] Geoapify geo, Guid? selection = null, [FromForm] string? nearPin = null)
    {
        var settings = database.OnlineSettings.Find(1)!;
        if (!settings.TakingOrders || checkoutToken == Guid.Empty || cart.GetVersion() != checkoutToken || cart.GetItems().Count == 0)
            return BadRequest(new { error = "Đơn hàng hoặc cài đặt đã thay đổi. Vui lòng mở lại trang thanh toán." });
        if (nearPin != null)
        {
            var nearby = await geo.Reverse(nearPin, HttpContext.RequestAborted);
            if (nearby == null)
                return BadRequest(new { error = "Chưa tìm được địa chỉ gần ghim. Hãy thử lại hoặc nhập địa chỉ." });
            var id = Guid.NewGuid();
            cache.Set((checkoutToken, settings.Revision, id), nearby, TimeSpan.FromMinutes(30));
            return Json(new { choices = new[] { new { id, nearby.Label, nearby.Pin } } });
        }
        return await PriceDestination(settings, cache, checkoutToken, address, selection);
    }

    [HttpPost, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("shipping")]
    public async Task<IActionResult> Estimate([FromForm] string? address, [FromServices] IMemoryCache cache,
        [FromForm] Guid? selection = null)
    {
        var settings = database.OnlineSettings.Find(1)!;
        if (!settings.TakingOrders)
            return BadRequest(new { error = "Quán đang tạm ngừng nhận đơn." });
        if (address?.Trim().Length is not (>= 6 and <= 400))
            return BadRequest(new { error = "Nhập địa chỉ nhận hàng từ 6 đến 400 ký tự." });

        // An estimate has no cart and never hands out a checkout quote.
        return await PriceDestination(settings, cache, Guid.Empty, address, selection);
    }

    private async Task<IActionResult> PriceDestination(OnlineSettings settings, IMemoryCache cache,
        Guid checkoutToken, string? address, Guid? selection)
    {
        var candidates = new List<DeliveryChoice>();
        string? deliveryPin, location, lookupError = null;
        if (selection is Guid key)
        {
            if (!cache.TryGetValue((checkoutToken, settings.Revision, key), out DeliveryChoice? chosen) &&
                checkoutToken != Guid.Empty)
                cache.TryGetValue(("menu-estimate", settings.Revision, key), out chosen);
            if (chosen == null || chosen.Label != address?.Trim())
                return BadRequest(new { error = "Gợi ý đã hết hạn. Hãy tìm lại địa chỉ." });
            deliveryPin = chosen.Pin;
            location = chosen.Label;
        }
        else
            (deliveryPin, location, lookupError) = await lookup.Find(address, HttpContext.RequestAborted, settings.ShopPin, settings.MaxKm, candidates);
        var choices = candidates.Select(candidate =>
        {
            var id = Guid.NewGuid();
            cache.Set((checkoutToken, settings.Revision, id), candidate, TimeSpan.FromMinutes(30));
            return new { id, candidate.Label, candidate.Pin };
        }).ToArray();
        if (lookupError != null) return BadRequest(new { error = lookupError, choices });
        var (token, error) = await routes.Calculate(settings, checkoutToken, address, deliveryPin, HttpContext.RequestAborted);
        if (error != null) return BadRequest(new { error, choices, deliveryPin });
        if (routes.Read(settings, checkoutToken, address, deliveryPin, token) is not { } quote)
            return BadRequest(new { error = "Báo giá đã hết hạn. Vui lòng tính lại phí giao." });
        var (meters, remainingMs) = quote;
        if (checkoutToken == Guid.Empty)
        {
            var id = Guid.NewGuid();
            cache.Set(("menu-estimate", settings.Revision, id),
                new DeliveryChoice(address!.Trim(), deliveryPin!), TimeSpan.FromMinutes(10));
            return Json(new { id, meters, location, fee = settings.FeeFor(meters) });
        }
        return Json(new { token, meters, remainingMs, deliveryPin, location, choices, fee = settings.FeeFor(meters) });
    }

    // POST /Cart/Checkout
    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("checkout")]
    public async Task<IActionResult> Checkout(CheckoutViewModel model, bool preview)
    {
        // A background refresh can never be interpreted as an order confirmation.
        if (Request.Headers["X-Checkout-Refresh"] == "1") preview = true;
        var owner = OrderOwner.From(HttpContext);
        if (owner.IsEmpty || model.CheckoutToken == Guid.Empty)
            return RedirectToAction(nameof(Checkout));

        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{owner.CheckoutKey}:{model.CheckoutToken:N}"));
        var orderId = Convert.ToHexStringLower(hash.AsSpan(0, 16));
        if (orders.Exists(orderId, owner))
            return OrderHistory(orderId);

        var items = cart.GetItems();
        if (items.Count == 0)
        {
            TempData["Error"] = "Giỏ hàng của bạn đang trống.";
            return RedirectToAction(nameof(Index));
        }

        var cartChanged = cart.GetVersion() != model.CheckoutToken;
        if (!RefreshCart(items, out var pricesChanged, out var subtotal))
            return RedirectToAction(nameof(Index));

        // Ignore incomplete checkout fields for a preview, but keep change warnings.
        if (preview)
        {
            ModelState.Clear();
            model.CheckoutToken = cart.GetVersion();
        }

        if (cartChanged && pricesChanged)
            ModelState.AddModelError("", "Giỏ hàng đã thay đổi. Tên hoặc giá món đã thay đổi. Hãy kiểm tra số lượng và tổng tiền trước khi xác nhận.");
        else if (cartChanged)
            ModelState.AddModelError("", "Giỏ hàng đã thay đổi. Vui lòng kiểm tra món và tổng tiền rồi xác nhận lại.");
        else if (pricesChanged)
            ModelState.AddModelError("", "Tên hoặc giá món đã thay đổi. Vui lòng kiểm tra tổng tiền và xác nhận lại.");

        var settings = database.OnlineSettings.Find(1)!;
        var oldFee = model.QuotedFee;
        var oldDiscount = model.QuotedVoucher;
        var oldPercent = model.QuotedLoyaltyPercent;
        var oldCost = model.QuotedLoyaltyCost;
        if (!User.IsInRole("Admin") && !string.IsNullOrWhiteSpace(model.PointsUserName)) return Forbid();
        if (preview)
        {
            if (routes.Read(settings, model.CheckoutToken, model.Address, model.DeliveryPin, model.RouteToken) == null)
            {
                var match = await lookup.Find(model.Address, HttpContext.RequestAborted, settings.ShopPin, settings.MaxKm);
                model.DeliveryPin = match.Pin;
                if (match.Error != null) ModelState.AddModelError("", match.Error);
                else
                {
                    var result = await routes.Calculate(settings, model.CheckoutToken, model.Address, model.DeliveryPin, HttpContext.RequestAborted);
                    model.RouteToken = result.Token;
                    if (result.Error != null) ModelState.AddModelError("", result.Error);
                }
            }
        }
        BuildCheckoutModel(model, items, subtotal);
        if (preview || ViewData["Closed"] is true) return View(model);
        if (oldFee != model.QuotedFee || oldDiscount != model.QuotedVoucher || oldPercent != model.QuotedLoyaltyPercent ||
            oldCost != model.QuotedLoyaltyCost)
            ModelState.AddModelError("", "Tổng tiền hoặc ưu đãi đã thay đổi. Kiểm tra và xác nhận lại.");

        var bankTransfer = transferSettings.ForCheckout(database, environment);
        var isTransfer = model.PaymentMethod == "transfer";
        if (model.PaymentMethod != "cash" && (!isTransfer || !bankTransfer.IsAvailable))
            ModelState.AddModelError("", "Phương thức thanh toán này hiện không khả dụng. Vui lòng chọn lại.");
        else if (isTransfer && model.Total == 0)
            ModelState.AddModelError("", "Đơn không có số tiền cần chuyển. Vui lòng chọn thanh toán khi nhận hàng.");

        if (!ModelState.IsValid) return View(model);

        var utcNow = DateTime.UtcNow;
        var order = new Order
        {
            Id = orderId,
            CustomerAccountId = owner.AccountId,
            CreatedByStaff = User.IsInRole("Admin"),
            AssistedCustomerId = model.AssistedCustomerId,
            CustomerKey = owner.GuestKey ?? "",
            CustomerName = model.RecipientName.Trim(),
            CustomerPhone = model.RecipientPhone.Trim(),
            DeliveryAddress = model.Address.Trim(),
            DeliveryFee = model.QuotedFee,
            DeliveryPin = model.DeliveryPin,
            RouteMeters = model.RouteMeters,
            Voucher = model.Voucher,
            VoucherDiscount = model.QuotedVoucher,
            FreeShippingDiscount = model.FreeShippingDiscount,
            Items = items.Select(i => new OrderItem
            {
                ItemId = i.ItemId,
                Name = i.Name,
                Price = i.Price,
                Quantity = i.Quantity,
                Ice = i.Ice,
                Sugar = i.Sugar,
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
            ManualTransfer = isTransfer && !transferSettings.HasWebhook,
            Status = OrderStatus.Pending,
            CreatedAtUtc = utcNow,
            CreatedAt = utcNow.AddHours(7),
            UpdatedAt = utcNow.AddHours(7)
        };

        var (unavailableItem, discountChanged, menuChanged) = orders.Add(order, model.QuotedLoyaltyPercent,
            model.QuotedLoyaltyCost, model.SkipLoyalty, settings.Revision, model.CheckoutToken);
        if (discountChanged)
        {
            database.Entry(settings).Reload();
            ModelState.AddModelError("", "Cấu hình quán hoặc ưu đãi đã thay đổi. Vui lòng kiểm tra tổng tiền và xác nhận lại.");
            return View(BuildCheckoutModel(model, items, subtotal));
        }
        if (menuChanged)
        {
            if (!RefreshCart(items, out _, out subtotal))
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError("", "Tên hoặc giá món đã thay đổi. Vui lòng kiểm tra tổng tiền và xác nhận lại.");
            return View(BuildCheckoutModel(model, items, subtotal));
        }
        if (unavailableItem != null)
        {
            TempData["Error"] = $"Món {unavailableItem} đã hết hàng hoặc không đủ số lượng. Vui lòng kiểm tra lại giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }
        if (owner.AccountId == null) cart.ClearSessionCart();
        try
        {
            var version = await database.AdminAccounts.Where(a => a.UserName == CafeDuaHau.Services.AdminSetup.UserName).Select(a => (long?)a.LoginVersion).SingleOrDefaultAsync();
            await hub.Clients.Group($"chat-admins:{version}").SendAsync("NewOrder", order.Id);
        }
        catch (Exception ex) { logger.LogWarning(ex, "Could not notify admin of new order"); }
        if (owner.GuestKey is not null)
            OrderOwner.RememberOwner(HttpContext, owner.GuestKey);

        if (!isTransfer) TempData["Success"] = $"Đã đặt đơn #{orderId[^6..].ToUpperInvariant()}.";
        return isTransfer ? RedirectToAction("Payment", "Orders", new { id = orderId }) : OrderHistory(orderId);
    }

    private RedirectToActionResult OrderHistory(string orderId) =>
        RedirectToAction("Index", "Orders", null, $"order-{orderId}");

    private static string? InvalidSelection(CartItem line, MenuItem item, out int price)
    {
        var selected = item.GetUnitPrice(line.Size);
        price = selected.GetValueOrDefault();
        if (selected == null)
            return line.Size == null ? "Món này cần chọn kích cỡ." : $"Size {line.Size} đã ngừng bán.";
        if (!item.HasDrinkOptions && (line.Sugar.HasValue || line.Ice.HasValue))
            return "Món này không còn tùy chọn đường hoặc đá.";
        return null;
    }

    private bool RefreshCart(List<CartItem> items, out bool pricesChanged, out int subtotal)
    {
        pricesChanged = false;
        subtotal = 0;
        var ids = items.Select(item => item.ItemId).Distinct().ToList();
        var menu = database.MenuItems.AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .ToDictionary(item => item.Id);

        foreach (var item in items)
        {
            if (!menu.TryGetValue(item.ItemId, out var current) || !current.IsAvailable)
            {
                TempData["Error"] = $"Món {item.Name} hiện không thể đặt. Vui lòng xóa món khỏi giỏ.";
                return false;
            }

            if (InvalidSelection(item, current, out var salePrice) is string reason)
            {
                TempData["Error"] = $"{item.Name} · {reason} Vui lòng sửa lựa chọn hoặc xóa món khỏi giỏ.";
                return false;
            }

            pricesChanged |= item.Price != salePrice || item.Name != current.Name;
            item.OriginalPrice = current.HasSizes
                ? current.Sizes.Single(option => option.Label == item.Size).Price
                : current.Price;
            item.Price = salePrice;
            item.Name = current.Name;
        }

        foreach (var group in items.GroupBy(item => item.ItemId))
        {
            var item = menu[group.Key];
            if (item.StockQuantity is int stock && group.Sum(line => line.Quantity) > stock)
            {
                TempData["Error"] = $"Món {item.Name} chỉ còn {stock} phần. Vui lòng giảm số lượng trong giỏ hàng.";
                return false;
            }
        }

        cart.Save(items);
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
        ViewData["Paused"] = !database.OnlineSettings.Find(1)!.TakingOrders;
        var ids = items.Select(i => i.ItemId).Distinct().ToList();
        var menu = database.MenuItems.AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionary(m => m.Id);
        ViewData["CartMenu"] = menu;
        var invalid = new Dictionary<string, string>();
        ViewData["InvalidSelections"] = invalid;
        foreach (var line in items)
        {
            if (!menu.TryGetValue(line.ItemId, out var item)) continue;
            if (InvalidSelection(line, item, out var price) is string reason)
            {
                invalid[line.Key] = reason;
                continue;
            }
            if (line.Name != item.Name) ViewData["NameChanged"] = true;
            if (line.Price != price) ViewData["PriceChanged"] = true;
            line.Price = price;
            line.Name = item.Name;
        }
        if (items.Count > 0) cart.Save(items);
        ViewData["CartStock"] = ids.ToDictionary(id => id,
            id => menu.TryGetValue(id, out var m) && m.IsAvailable ? m.StockQuantity : 0);
        if (items.Count > 0 && invalid.Count == 0 && OrderOwner.From(HttpContext).AccountId is Guid customer)
            ViewData["CartPercent"] = orders.GetLoyaltyOffer(customer, items.Sum(i => i.LineTotal)).DiscountPercent;
    }

    private Dictionary<string, int?> GetCartStock(List<CartItem> items)
    {
        var ids = items.Select(item => item.ItemId).Distinct().ToList();
        var stock = database.MenuItems.Where(item => ids.Contains(item.Id))
            .Select(item => new { item.Id, Available = item.IsPaused || item.IsSoldOut ? 0 : item.StockQuantity })
            .ToDictionary(item => item.Id, item => item.Available);
        return ids.ToDictionary(id => id, id => stock.TryGetValue(id, out var available) ? available : 0);
    }

    private List<SavedAddress> Addresses() => OrderOwner.From(HttpContext).AccountId is Guid id
        ? database.SavedAddresses.Where(a => a.CustomerId == id).OrderByDescending(a => a.IsDefault).ToList() : [];

    private CheckoutViewModel BuildCheckoutModel(CheckoutViewModel model, List<CartItem> items, int subtotal)
    {
        ViewData["CartStock"] = GetCartStock(items);
        model.Items = items;
        model.CheckoutToken = cart.GetVersion();
        ModelState.Remove(nameof(model.CheckoutToken));
        if (User.IsInRole("Admin") && !string.IsNullOrWhiteSpace(model.PointsUserName))
        {
            var normalized = model.PointsUserName.Trim().ToUpperInvariant();
            model.AssistedCustomerId = database.CustomerAccounts.Where(c => c.NormalizedUserName == normalized)
                .Select(c => (Guid?)c.Id).SingleOrDefault();
            if (model.AssistedCustomerId == null)
                ModelState.AddModelError(nameof(model.PointsUserName), "Không tìm thấy khách hàng. Kiểm tra tên đăng nhập hoặc để trống.");
        }
        // A staff-assisted order can earn credit for the recipient. Only an account owner may redeem it.
        var customer = OrderOwner.From(HttpContext).AccountId;
        (model.AvailableLoyaltyCost, model.AvailableLoyaltyPercent) = orders.GetLoyaltyOffer(customer, subtotal);
        ModelState.Remove(nameof(model.QuotedLoyaltyPercent));
        ModelState.Remove(nameof(model.QuotedLoyaltyCost));
        if (HttpMethods.IsPost(Request.Method)) model.Addresses = Addresses();
        var currentSettings = database.OnlineSettings.Find(1)!;
        ViewData["ShopRevision"] = currentSettings.Revision;
        ViewData["Closed"] = !currentSettings.TakingOrders;
        var error = CheckoutPricing.Apply(model, subtotal, currentSettings, routes, HttpMethods.IsPost(Request.Method));
        ViewData["CartPercent"] = model.QuotedLoyaltyPercent;
        ModelState.Remove(nameof(model.RouteToken));
        ModelState.Remove(nameof(model.QuotedFee));
        ModelState.Remove(nameof(model.QuotedVoucher));
        if (error != null) ModelState.AddModelError(model.InvalidVoucher ? nameof(model.Voucher) : "", error);
        var transfer = transferSettings.ForCheckout(database, environment);
        model.TransferConfigured = transfer.IsAvailable;
        model.TransferAvailable = model.TransferConfigured && model.Total > 0;
        if (!model.TransferAvailable && model.PaymentMethod == "transfer" && !HttpMethods.IsPost(Request.Method))
        {
            model.PaymentMethod = "cash";
            ModelState.Remove(nameof(model.PaymentMethod));
        }
        model.HasQr = !string.IsNullOrWhiteSpace(transfer.BankCode);
        return model;
    }

    private IActionResult RedirectBack(string? returnUrl)
    {
        if (InlineCart)
        {
            var (count, total) = cart.GetSummary();
            return Json(new { count, total, error = TempData["Error"], success = TempData["Success"] });
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Menu");
    }
}
