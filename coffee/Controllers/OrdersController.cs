using Microsoft.AspNetCore.DataProtection;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using QRCoder;

namespace CafeDuaHau.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdersController(OrderRepository orders, CafeDbContext database, CartService cart, BankTransfer bankTransfer, IWebHostEnvironment environment,
    IDataProtectionProvider protection, TimeProvider? clock = null) : Controller
{
    [HttpGet]
    public IActionResult Stages([FromQuery] string[] ids) =>
        Json(orders.Stages(OrderOwner.From(HttpContext), ids.Take(OrderRepository.HistoryPageSize).ToArray()));

    private sealed record LookupCursor(string Phone, DateTime AsOfUtc, int Page, DateTime FirstTime, string FirstId,
        DateTime LastTime, string LastId);

    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("order-lookup")]
    public async Task<IActionResult> Lookup([FromForm] string? lookup, [FromForm] string? cursor = null,
        [FromForm] int page = 1)
    {
        // Return only read-only results. The normal history includes private notes and actions.
        IActionResult Results() => View("Index", new List<Order>());
        ViewData["LookupFailed"] = true;
        ViewData.Remove("LookupResult");
        ViewData.Remove("LookupError");
        var owner = OrderOwner.From(HttpContext);
        var admin = User.IsInRole("Admin");
        var member = User.IsInRole("Customer");
        var guest = !admin && !member;
        var query = database.Orders.AsNoTracking();
        var demo = IsLocalDemo();
        ViewData["DemoLookup"] = demo;
        if (!admin && !demo)
        {
            if (member)
                query = query.Where(o => o.CustomerAccountId == owner.AccountId && o.CustomerAccountId != null);
            else
                query = query.Where(o => o.CustomerAccountId == null && o.AssistedCustomerId == null &&
                    (o.CreatedByStaff == false || (owner.GuestKey != null && o.CustomerKey == owner.GuestKey && o.CreatedByStaff == null)));
        }
        else if (!admin)
            query = query.Where(o => o.CreatedByStaff != true && o.AssistedCustomerId == null);

        const int size = OrderRepository.HistoryPageSize;
        var ct = HttpContext.RequestAborted;
        var input = lookup?.Trim() ?? "";
        var pager = protection.CreateProtector("Orders.Lookup.Phone.v3", CustomerIdentity.ViewScope(User),
            admin ? "admin" : member ? "member" : "guest", owner.CheckoutKey ?? "none").ToTimeLimitedDataProtector();
        LookupCursor? boundary = null;
        if (cursor != null && input.Length == 0)
        {
            if (cursor.Length > 1024) return Results();
            try
            {
                boundary = System.Text.Json.JsonSerializer.Deserialize<LookupCursor>(pager.Unprotect(cursor));
                if (boundary == null || Math.Abs((long)page - boundary.Page) != 1) return Results();
                input = boundary.Phone;
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                ViewData["LookupError"] = "Phiên tra cứu đã hết hạn. Vui lòng nhập lại số điện thoại.";
                return Results();
            }
        }
        else page = 1;
        if (input.Length > 33) return Results();
        var code = (input.StartsWith('#') ? input[1..] : input).ToLowerInvariant();
        var phone = new string(input.Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-').ToArray());
        if (phone.StartsWith("+84") && phone.Length == 12) phone = "0" + phone[3..];
        var byPhone = phone.Length == 10 && phone.StartsWith('0') && phone.All(char.IsAsciiDigit);
        if (!byPhone && !(code.Length is 6 or 32 && code.All(Uri.IsHexDigit)))
        {
            ViewData["LookupError"] = "Nhập số điện thoại 10 chữ số hoặc mã đơn gồm 6 hay 32 ký tự.";
            return Results();
        }

        query = byPhone ? query.Where(o => o.CustomerPhone == phone) :
            code.Length == 6 ? query.Where(o => o.Id.EndsWith(code)) : query.Where(o => o.Id == code);
        // Keep the original upper bound when paging, but never return an order that has aged out.
        // Older rows store only the local time in Vietnam (UTC+7).
        var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var throughUtc = boundary?.AsOfUtc ?? now;
        var throughLocal = throughUtc.AddHours(7);
        var sinceLocal = now.AddHours(7).AddMonths(-1);
        var sinceUtc = sinceLocal.AddHours(-7);
        var matchesQuery = query.Where(o => o.CreatedAtUtc.HasValue
            ? o.CreatedAtUtc >= sinceUtc && o.CreatedAtUtc <= throughUtc
            : o.CreatedAt >= sinceLocal && o.CreatedAt <= throughLocal);
        if (page < 1) return Results();
        query = matchesQuery;
        var backwards = boundary != null && page < boundary.Page;
        // Seek from a signed edge of the current page. Inserting newer orders cannot shift page 2.
        if (boundary != null)
        {
            query = backwards
                ? query.Where(o => o.CreatedAt > boundary.FirstTime ||
                    (o.CreatedAt == boundary.FirstTime && string.Compare(o.Id, boundary.FirstId) > 0))
                : query.Where(o => o.CreatedAt < boundary.LastTime ||
                    (o.CreatedAt == boundary.LastTime && string.Compare(o.Id, boundary.LastId) < 0));
        }
        var sorted = backwards ? query.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id)
            : query.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id);
        // A matching phone or code never grants access to order actions or contact details.
        // Outside the local demo, other guest sessions see a summary only.
        var key = owner.GuestKey;
        var rows = await sorted.Take(byPhone ? size : 2)
            .Select(o => new
            {
                o.Id, o.Status, o.CreatedAtUtc, o.CreatedAt,
                o.CancellationRequestId, o.CancellationDeniedUtc, o.TransferReportedAtUtc, o.TransferConfirmedAtUtc, o.ManualTransfer,
                Own = admin || (member && o.CustomerAccountId == owner.AccountId && o.CustomerAccountId != null)
                    || (guest && key != null && o.CustomerAccountId == null && o.CustomerKey == key),
                o.CustomerName, o.CustomerPhone, o.DeliveryAddress,
                o.CreatedByStaff, o.AssistedCustomerId, o.CustomerAccountId,
                o.TotalAmount, o.PaymentMethod, o.BankTransferDemo, o.DeliveryFee, o.VoucherDiscount, o.LoyaltyDiscountAmount, o.LoyaltyDiscountPercent, o.FreeShippingDiscount, o.Voucher,
                Items = o.Items.Select(i => new { i.ItemId, i.Name, i.Size, i.Price, i.OriginalPrice, i.Quantity, i.Sugar, i.Ice, i.Topping, i.Note }).ToList()
            }).ToListAsync(ct);
        if (rows.Count == 0) return Results();
        if (!byPhone && rows.Count > 1)
        {
            ViewData["LookupError"] = "Mã ngắn trùng nhiều đơn. Hãy nhập mã đầy đủ hoặc số điện thoại người nhận.";
            return Results();
        }
        // The initial partial page already contains every match. Count before applying the cursor on other pages.
        var total = boundary == null && rows.Count < size ? rows.Count : await matchesQuery.CountAsync(ct);
        var pages = (int)Math.Ceiling(total / (double)size);
        if (page > pages) return Results();
        if (backwards) rows.Reverse();
        var nextCursor = pages > 1 ? pager.Protect(System.Text.Json.JsonSerializer.Serialize(
            new LookupCursor(phone, throughUtc, page, rows[0].CreatedAt, rows[0].Id, rows[^1].CreatedAt, rows[^1].Id)),
            TimeSpan.FromMinutes(10)) : null;
        var ids = rows.Where(o => demo || o.Own).SelectMany(o => o.Items).Select(i => i.ItemId).Distinct().ToList();
        Dictionary<string, string> images = ids.Count == 0 ? [] : await database.MenuItems.AsNoTracking().Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.ImageUrl }).ToDictionaryAsync(m => m.Id, m => m.ImageUrl, ct);
        var paidCancellations = rows.Where(o => o.Own && o.Status == OrderStatus.Cancelled &&
            o.TransferConfirmedAtUtc.HasValue && !o.BankTransferDemo).Select(o => o.Id).ToList();
        HashSet<string> refunded = paidCancellations.Count == 0 ? [] :
            await database.Database.SqlQueryRaw<string>("SELECT OrderId AS [Value] FROM OrderEvents WHERE IsRefund=1")
                .Where(id => paidCancellations.Contains(id)).ToHashSetAsync(ct);
        var available = bankTransfer?.CanDisplayPayment(environment) == true;
        var matches = rows.Select(o => new LookupOrder(
            o.Id[^6..].ToUpperInvariant(), o.Status, o.Status.Label(), Order.OriginLabel(o.CreatedByStaff, o.AssistedCustomerId, o.CustomerAccountId),
            o.CreatedAtUtc?.AddHours(7) ?? o.CreatedAt,
            admin ? o.CustomerName : o.Own ? Privacy.OrderName(o.CustomerName) : null,
            admin ? o.CustomerPhone : o.Own ? Privacy.OrderPhone(o.CustomerPhone) : null,
            admin ? o.DeliveryAddress : o.Own ? Privacy.OrderArea(o.DeliveryAddress) : null,
            !o.Own ? null : o.TotalAmount == 0 ? "Không cần thanh toán" : o.BankTransferDemo ? "Chuyển khoản mô phỏng" :
            o.PaymentMethod == "transfer" ? "Chuyển khoản" : "Tiền mặt (COD)",
            demo || o.Own ? o.Items.Select(i => new LookupItem(i.ItemId, i.Name, i.Size, i.Price, i.Quantity,
                o.Own ? CafeDuaHau.Helpers.DrinkLabel.Format(i.Sugar, i.Ice, i.Topping) : null,
                o.Own ? i.Note : null, o.Own ? i.OriginalPrice : null)).ToList() : [],
            demo || o.Own ? o.DeliveryFee : 0,
            demo || o.Own ? o.VoucherDiscount + o.LoyaltyDiscountAmount : 0, demo || o.Own ? o.TotalAmount : null,
            demo || o.Own ? o.FreeShippingDiscount : null,
            o.Own ? OrderProgress.For(new Order
            {
                Status = o.Status, CreatedAt = o.CreatedAt, CreatedAtUtc = o.CreatedAtUtc, RefundRecorded = refunded.Contains(o.Id),
                PaymentMethod = o.PaymentMethod, ManualTransfer = o.ManualTransfer, BankTransferDemo = o.BankTransferDemo,
                TransferReportedAtUtc = o.TransferReportedAtUtc, TransferConfirmedAtUtc = o.TransferConfirmedAtUtc,
                CancellationRequestId = o.CancellationRequestId, CancellationDeniedUtc = o.CancellationDeniedUtc
            }, now, available) : null,
            o.Own && !admin ? o.Id : null,
            !o.Own || o.Status is OrderStatus.Delivered or OrderStatus.Cancelled || !o.CancellationRequestId.HasValue
                ? null : o.CancellationDeniedUtc.HasValue
                    ? "Quán đã từ chối yêu cầu hủy. Vui lòng liên hệ quán nếu cần hỗ trợ."
                    : $"{o.Status.Label()} · Đơn vẫn có hiệu lực đến khi quán duyệt hủy.",
            o.Own ? o.Voucher : null, o.Own ? o.LoyaltyDiscountAmount : null,
            o.Own ? o.LoyaltyDiscountPercent : 0)).ToList();
        ViewData["LookupFailed"] = false;
        ViewData["LookupResult"] = new OrderLookupPage(matches, total, page, pages,
            nextCursor, images);
        return Results();
    }

    private bool IsLocalDemo()
    {
        if (bankTransfer?.Demo != true || !environment.IsDevelopment() ||
            HttpContext.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip))
            return false;
        var connection = database.Database.GetDbConnection();
        return connection.Database == "CafeDuaHauTest_WebDemo" &&
            connection.DataSource.Equals(@"(localdb)\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase);
    }

    // Calculate the current page only when the customer opens the link. New orders may have shifted it.
    [HttpGet]
    public async Task<IActionResult> Locate(string id)
    {
        var owner = OrderOwner.From(HttpContext);
        if (owner.IsEmpty || !Guid.TryParseExact(id, "N", out _)) return NotFound();
        var history = database.Orders.AsNoTracking();
        history = owner.AccountId.HasValue
            ? history.Where(o => o.CustomerAccountId == owner.AccountId)
            : history.Where(o => o.CustomerAccountId == null && o.CustomerKey == owner.GuestKey);
        var offset = await history.Where(o => o.Id == id)
            .Select(o => (int?)history.Count(x => x.CreatedAt > o.CreatedAt ||
                (x.CreatedAt == o.CreatedAt && string.Compare(x.Id, o.Id) > 0)))
            .SingleOrDefaultAsync(HttpContext.RequestAborted);
        if (!offset.HasValue) return NotFound();
        var page = offset.Value / OrderRepository.HistoryPageSize + 1;
        return RedirectToAction(nameof(Index), null, new { page }, $"order-{id}");
    }

    public IActionResult Index(int page = 1)
    {
        ViewData["DemoLookup"] = IsLocalDemo();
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
    public IActionResult SubmitRefund([FromForm] string id, [FromForm] string? refundBank,
        [FromForm] string? refundAccount, [FromForm] string? refundName, int page = 1)
    {
        var payee = new RefundRecipient(refundBank ?? "", refundAccount?.Trim() ?? "", refundName?.Trim() ?? "");
        var saved = ModelState.IsValid && orders.SubmitRefund(id, OrderOwner.From(HttpContext), payee);
        TempData[saved ? "Success" : "Error"] = saved ? "Đã gửi thông tin nhận hoàn tiền." :
            "Không thể lưu. Kiểm tra thông tin hoặc liên hệ quán nếu đã gửi trước đó.";
        return RedirectToAction(nameof(Index), null, new { page }, $"order-{id}");
    }

    [HttpPost]
    public IActionResult Cancel(string id, int page = 1, bool requestApproval = false,
        [FromForm] string? refundBank = null, [FromForm] string? refundAccount = null, [FromForm] string? refundName = null)
    {
        RefundRecipient? refund = null;
        if (refundBank != null || refundAccount != null || refundName != null)
        {
            refund = new(refundBank ?? "", refundAccount?.Trim() ?? "", refundName?.Trim() ?? "");
            if (!refund.Valid)
            {
                TempData["Error"] = "Chưa hủy đơn. Nhập đủ ngân hàng, số tài khoản, tên chủ tài khoản hoặc để trống cả ba.";
                return RedirectToAction(nameof(Index), null, new { page }, $"order-{id}");
            }
        }
        var result = orders.Cancel(id, OrderOwner.From(HttpContext), requestApproval, refund);
        if (result == OrderStatusUpdateResult.Updated)
            TempData["Success"] = "Đã hủy đơn hàng thành công.";
        else if (result == OrderStatusUpdateResult.PaidCancellation)
            TempData["Success"] = "Đã hủy đơn. Bạn có thể theo dõi trạng thái hoàn tiền trong Đơn của tôi.";
        else if (result == OrderStatusUpdateResult.Requested)
            TempData["Success"] = "Đã gửi yêu cầu hủy. Đơn vẫn có hiệu lực đến khi quán duyệt.";
        else
            TempData["Error"] = result == OrderStatusUpdateResult.StockLimitExceeded
                ? "Chưa thể hủy đơn vì tồn kho đã đạt giới hạn. Vui lòng liên hệ cửa hàng."
                : "Không thể hủy đơn này. Chỉ nhận yêu cầu trong 5 phút đầu, khi đơn còn hiệu lực.";

        return RedirectToAction(nameof(Index), null, new { page }, $"order-{id}");
    }
}
