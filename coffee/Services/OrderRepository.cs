using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public enum OrderStatusUpdateResult
{
    Unchanged,
    Updated,
    Requested,
    PaidCancellation,
    StockLimitExceeded
}

public partial class OrderRepository(CafeDbContext database, Microsoft.AspNetCore.DataProtection.IDataProtectionProvider? protection = null)
{
    public static DateTime VietnamToday => DateTime.UtcNow.AddHours(7).Date;

    public bool Exists(string orderId, OrderOwner owner) =>
        ForOwner(owner).Any(order => order.Id == orderId);

    private IQueryable<Order> ForOwner(OrderOwner owner)
    {
        if (owner.AccountId is Guid accountId)
            return database.Orders.Where(order => order.CustomerAccountId == accountId);

        return !string.IsNullOrEmpty(owner.GuestKey)
            ? database.Orders.Where(order => order.CustomerAccountId == null && order.CustomerKey == owner.GuestKey)
            : database.Orders.Where(order => false);
    }

    public sealed record OrderStage(OrderStatus Status, string Review, bool Reported, bool Confirmed, bool Refunded, string RefundStage);

    public Dictionary<string, OrderStage> Stages(OrderOwner owner, string[] ids)
    {
        var rows = ForOwner(owner).Where(o => ids.Contains(o.Id)).Select(o => new
        {
            o.Id, o.Status, Reported = o.TransferReportedAtUtc.HasValue, Confirmed = o.TransferConfirmedAtUtc.HasValue,
            Review = o.CancellationDeniedUtc != null ? "denied" : o.CancellationRequestId != null && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Delivered ? "pending" : ""
        }).ToList();
        var cancelled = rows.Where(o => o.Status == OrderStatus.Cancelled && o.Confirmed).Select(o => o.Id).ToArray();
        var refunded = cancelled.Length == 0 ? new HashSet<string>() :
            database.Database.SqlQueryRaw<string>("SELECT OrderId AS [Value] FROM OrderEvents WHERE IsRefund=1")
                .Where(id => cancelled.Contains(id)).ToHashSet();
        var instructions = RefundsFor(cancelled);
        return rows.ToDictionary(o => o.Id, o => new OrderStage(o.Status, o.Review, o.Reported, o.Confirmed,
            refunded.Contains(o.Id), instructions.GetValueOrDefault(o.Id)?.Stage ?? ""));
    }

    public List<string> WaitingIds(OrderOwner owner, string[] ids) =>
        AwaitingTransfer(ForOwner(owner)).Where(o => ids.Contains(o.Id)).Select(o => o.Id).ToList();

    public long GetRevenue(DateTime start, DateTime end)
    {
        var utcStart = start > DateTime.MinValue.AddHours(7) ? start.AddHours(-7) : DateTime.MinValue;
        var utcEnd = end.AddHours(-7);
        return database.Orders
            .Where(order => order.Status == OrderStatus.Delivered &&
                ((order.DeliveredAtUtc >= utcStart && order.DeliveredAtUtc < utcEnd) ||
                 (order.DeliveredAtUtc == null && order.UpdatedAt >= start && order.UpdatedAt < end)))
            .Sum(order => (long)order.TotalAmount);
    }

    public const int HistoryPageSize = 10;
    public (List<Order> Orders, int Page, int PageCount, int Total) GetByOwner(OrderOwner owner, int page)
    {
        if (owner.IsEmpty) return ([], 1, 1, 0);
        var query = ForOwner(owner).AsNoTracking();
        var total = query.Count();
        var result = GetPage(query, page, HistoryPageSize, total);
        return (result.Orders, result.Page, result.PageCount, total);
    }

    public Order? Find(string id, OrderOwner owner) =>
        ForOwner(owner).AsNoTracking().SingleOrDefault(order => order.Id == id);

    // Both the dashboard and the live notification use the same status definitions.
    internal static OrderCounts CountOrders(IQueryable<Order> orders) =>
        orders.GroupBy(o => 1).Select(g => new OrderCounts(
            g.Count(), g.Count(o => o.Status == OrderStatus.Pending),
            g.Count(o => o.Status == OrderStatus.Pending && o.PaymentMethod == "transfer" && o.TransferConfirmedAtUtc == null),
            g.Count(o => o.Status == OrderStatus.Delivered),
            g.Count(o => o.Status == OrderStatus.Pending && o.CancellationRequestId != null && o.CancellationDeniedUtc == null),
            g.Count(o => (o.Status == OrderStatus.Pending || o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Shipping)
                && o.CancellationRequestId != null && o.CancellationDeniedUtc == null)))
            .SingleOrDefault() ?? new OrderCounts(0, 0, 0, 0, 0, 0);

    public OrderDashboard Dashboard(string? keyword, int page, OrderStatus? stage, string? payment)
    {
        var orders = database.Orders.AsNoTracking();
        var deadline = DateTime.UtcNow.AddMinutes(-Order.PaymentMinutes);
        var review = AwaitingTransfer(orders).Where(o => o.ManualTransfer &&
            (o.TransferReportedAtUtc != null || (o.CreatedAtUtc ?? o.CreatedAt.AddHours(-7)) <= deadline));
        var counts = CountOrders(orders);
        if (stage.HasValue) orders = orders.Where(o => o.Status == stage.Value);
        orders = payment switch
        {
            "support" => orders.Where(o => database.DeliveryClaims.Any(c => c.OrderId == o.Id && c.RepliedUtc == null)),
            "cancellation" => PendingCancellations(orders),
            "review" => stage is null or OrderStatus.Pending ? review : orders.Where(o => false),
            "waiting" => AwaitingTransfer(orders),
            "transfer" => orders.Where(o => o.PaymentMethod == "transfer"),
            "cash" => orders.Where(o => o.PaymentMethod == "cash" && o.TotalAmount > 0),
            "free" => orders.Where(o => o.TotalAmount == 0),
            _ => orders
        };
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            var orderCode = term.TrimStart('#');
            orders = orders.Where(order =>
                (orderCode.Length > 0 && order.Id.Contains(orderCode)) ||
                order.CustomerName.Contains(term) ||
                order.CustomerPhone.Contains(term) ||
                database.CustomerAccounts.Any(customer =>
                    (customer.Id == order.CustomerAccountId || customer.Id == order.AssistedCustomerId) &&
                    customer.UserName.Contains(term)));
        }

        var total = orders.Count();
        var result = GetPage(orders, page, OrderDashboard.PageSize, total);
        return new(result.Orders, result.Page, result.PageCount, total, counts, keyword?.Trim(), stage, payment) { CancellationCount = counts.Cancellations, NeedsReview = review.Count() };
    }

    private (List<Order> Orders, int Page, int PageCount) GetPage(IQueryable<Order> orders, int page, int pageSize = 20, int? total = null)
    {
        var pageCount = Math.Max(1, (int)Math.Ceiling((total ?? orders.Count()) / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var results = orders.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var cancelled = results.Where(o => o.Status == OrderStatus.Cancelled && o.TransferConfirmedAtUtc != null).ToList();
        if (cancelled.Count > 0)
        {
            var ids = cancelled.Select(o => o.Id).ToList();
            var refunded = database.Database.SqlQueryRaw<string>("SELECT OrderId AS [Value] FROM OrderEvents WHERE IsRefund=1")
                .Where(id => ids.Contains(id)).ToHashSet();
            foreach (var order in cancelled) order.RefundRecorded = refunded.Contains(order.Id);
        }
        return (results, page, pageCount);
    }

    public (long Cost, int DiscountPercent) GetLoyaltyOffer(Guid? customerId, long subtotal)
    {
        if (!customerId.HasValue || subtotal is <= 0 or > int.MaxValue)
            return default;

        var rules = database.Database.CurrentTransaction != null && database.Database.IsSqlServer()
            ? database.LoyaltySettings.FromSqlRaw("SELECT * FROM LoyaltySettings WITH (HOLDLOCK, ROWLOCK)")
            : database.LoyaltySettings;
        var rule = rules.AsNoTracking().Single();
        if (Order.CalculateLoyaltyDiscount((int)subtotal, rule.DiscountPercent) == 0)
            return default;

        var balance = GetPoints(customerId.Value);
        // The threshold unlocks one discount. Reserve the entire current balance so cancellation restores it exactly.
        return balance >= rule.RequiredOrders ? (balance, rule.DiscountPercent) : default;
    }

    public long GetPoints(Guid customerId) =>
        database.CustomerAccounts.Where(customer => customer.Id == customerId)
            .Select(customer => (long)customer.RegistrationBonusPoints + database.Orders
                .Where(order => (order.CustomerAccountId == customer.Id || order.AssistedCustomerId == customer.Id)
                    && order.Status != OrderStatus.Cancelled)
                .Sum(order => order.LoyaltyOrdersUsed > 0
                    ? -order.LoyaltyOrdersUsed
                    : order.Status == OrderStatus.Delivered ? 1L : 0L))
            .SingleOrDefault();

    public (string? UnavailableItem, bool DiscountChanged, bool MenuChanged) Add(Order order, int quotedDiscountPercent,
        long quotedCost, bool skipLoyalty, Guid revision, Guid cartRevision)
    {
        using var transaction = database.Database.BeginTransaction();
        var owner = new OrderOwner(order.CustomerAccountId, order.CustomerKey);
        // Serialize retries for this owner and protect account reward reservations.
        var resource = $"LoyaltyCheckout:{owner.CheckoutKey}";
        LockCheckout(resource);

        void LockCheckout(string key) =>
            database.Database.ExecuteSqlInterpolated($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {key}, @LockMode = 'Exclusive', @LockOwner = 'Transaction';
            IF @result < 0 THROW 50001, 'Could not acquire the customer checkout lock.', 1;
            """);
        if (Exists(order.Id, owner))
            return (null, false, false);

        var settings = database.OnlineSettings.FromSqlRaw("SELECT * FROM OnlineSettings WITH (HOLDLOCK)")
            .AsNoTracking().Single();
        if (settings.Revision != revision || !settings.TakingOrders) return (null, true, false);

        var offer = GetLoyaltyOffer(order.CustomerAccountId, order.TotalAmount);
        var vouchers = settings.ReadVouchers();
        var valid = vouchers.TryGetValue(order.Voucher ?? "", out var percent);
        var discounts = CheckoutPricing.Calculate(order.TotalAmount, offer.DiscountPercent, percent ?? 0, skipLoyalty);
        var cost = discounts.Points > 0 ? offer.Cost : 0;
        var appliedPercent = discounts.Points > 0 ? offer.DiscountPercent : 0;
        if ((!string.IsNullOrEmpty(order.Voucher) && !valid) ||
            (valid && percent == null) != order.FreeShippingDiscount.HasValue ||
            discounts.Voucher != order.VoucherDiscount || appliedPercent != quotedDiscountPercent || cost != quotedCost)
            return (null, true, false);

        order.LoyaltyOrdersUsed = cost;
        order.LoyaltyDiscountPercent = appliedPercent;
        order.LoyaltyDiscountAmount = discounts.Points;
        order.TotalAmount = checked(order.TotalAmount - order.LoyaltyDiscountAmount - order.VoucherDiscount + order.DeliveryFee);

        foreach (var group in order.Items.GroupBy(item => item.ItemId).OrderBy(group => group.Key))
        {
            var quantity = group.Sum(item => item.Quantity);
            var updated = database.MenuItems
                .Where(item => item.Id == group.Key && !item.IsSoldOut && !item.IsPaused &&
                    (item.StockQuantity == null || item.StockQuantity >= quantity))
                .ExecuteUpdate(update => update
                    .SetProperty(item => item.StockQuantity, item => item.StockQuantity - quantity)
                    .SetProperty(item => item.IsSoldOut, item => item.StockQuantity == quantity));
            if (updated == 0)
                return (group.First().Name, false, false);

            // The stock update locks this row against admin menu changes until the order commits.
            var current = database.MenuItems.AsNoTracking().Single(item => item.Id == group.Key);
            foreach (var line in group)
            {
                if (current.Name != line.Name || current.GetUnitPrice(line.Size) != line.Price ||
                    (!current.HasDrinkOptions && (line.Sugar.HasValue || line.Ice.HasValue)))
                    return (null, false, true);

                // Snapshot the validated size under the inventory lock, even when there is no promotion.
                line.OriginalPrice = current.HasSizes
                    ? current.Sizes.First(size => size.Label == line.Size).Price
                    : current.Price;
                line.StockDeducted = current.StockQuantity.HasValue;
            }
        }

        // Roll back inventory and the cart together if another device changed the order.
        if (order.CustomerAccountId is Guid id &&
            database.CustomerCarts.Where(c => c.CustomerId == id && c.Revision == cartRevision).ExecuteDelete() != 1)
            throw new CartConflictException();

        database.Orders.Add(order);
        database.SaveChanges();
        Log(order.Id, order.CreatedByStaff == true ? "Quản trị viên" : "Khách hàng", "Đã đặt đơn", "Placed");
        transaction.Commit();
        return (null, false, false);
    }

    private static IQueryable<Order> AwaitingTransfer(IQueryable<Order> orders) =>
        orders.Where(o => o.Status == OrderStatus.Pending && o.PaymentMethod == "transfer" &&
            o.TransferConfirmedAtUtc == null);

    public bool ReportTransfer(string id, OrderOwner owner)
    {
        using var tx = database.Database.BeginTransaction();
        var changed = AwaitingTransfer(ForOwner(owner))
            .Where(o => o.Id == id && o.ManualTransfer && !o.BankTransferDemo &&
                o.TotalAmount > 0 && o.TransferReportedAtUtc == null)
            .ExecuteUpdate(update => update.SetProperty(o => o.TransferReportedAtUtc, DateTime.UtcNow));
        if (changed != 1) return false;
        Log(id, "Khách hàng", "Khách báo đã chuyển khoản, chờ quán kiểm tra sao kê");
        tx.Commit();
        return true;
    }

    public OrderStatusUpdateResult RejectManualTransfer(string id, bool reported, string actor) =>
        Change(AwaitingTransfer(database.Orders).Where(o => o.ManualTransfer && (o.CancellationRequestId == null || o.CancellationDeniedUtc != null) &&
            o.TransferReportedAtUtc.HasValue == reported), id, OrderStatus.Cancelled, actor,
            "Đã kiểm tra sao kê, chưa nhận tiền. Hủy đơn và hoàn tồn kho.");

    public bool ConfirmManualTransfer(string id, string actor)
    {
        using var tx = database.Database.BeginTransaction();
        var updated = AwaitingTransfer(database.Orders)
            .Where(o => o.Id == id && o.ManualTransfer && !o.BankTransferDemo && o.TotalAmount > 0)
            .ExecuteUpdate(update => update.SetProperty(o => o.TransferConfirmedAtUtc, DateTime.UtcNow));
        if (updated != 1) return false;
        Log(id, actor, "Đã đối chiếu giao dịch trên tài khoản ngân hàng và xác nhận nhận đủ tiền", "Matched");
        tx.Commit();
        return true;
    }

    private IQueryable<Order> Expired() => AwaitingTransfer(database.Orders)
        .Where(o => !o.ManualTransfer)
        .Where(o => (o.CreatedAtUtc ?? o.CreatedAt.AddHours(-7)) <= DateTime.UtcNow.AddMinutes(-Order.PaymentMinutes - 5));

    public List<string> ExpiredIds() => Expired().Select(o => o.Id).ToList();

    public OrderStatusUpdateResult Expire(string id) =>
        Change(Expired(), id, OrderStatus.Cancelled, "Hệ thống", "Đã hủy do quá hạn chuyển khoản");

    public OrderStatusUpdateResult SetStatus(string id, OrderStatus status, bool transferConfirmed, OrderStatus? expectedStatus,
        Dictionary<string, int>? consumed = null, string actor = "Quản trị viên")
    {
        var active = ActiveOrders(database.Orders).Where(o => o.CancellationRequestId == null || o.CancellationDeniedUtc != null);
        if (status == OrderStatus.Cancelled)
            return Change(active.Where(o => o.Status == expectedStatus && (!o.ManualTransfer || o.TransferConfirmedAtUtc.HasValue) &&
                o.TransferConfirmedAtUtc.HasValue == transferConfirmed),
                id, status, actor, consumed: consumed);

        OrderStatus? previous = status switch
        {
            OrderStatus.Preparing => OrderStatus.Pending,
            OrderStatus.Shipping => OrderStatus.Preparing,
            OrderStatus.Delivered => OrderStatus.Shipping,
            _ => null
        };
        if (previous == null) return OrderStatusUpdateResult.Unchanged;
        return Change(active.Where(o => o.Status == previous &&
            (o.PaymentMethod != "transfer" || o.TransferConfirmedAtUtc.HasValue)), id, status, actor);
    }

    private OrderStatusUpdateResult Change(IQueryable<Order> orders, string id, OrderStatus status,
        string actor, string? detail = null, Dictionary<string, int>? consumed = null)
    {
        using var transaction = database.Database.BeginTransaction();
        var result = ApplyChange(orders, id, status, actor, detail, consumed);
        if (result == OrderStatusUpdateResult.Updated) transaction.Commit();
        return result;
    }

    private OrderStatusUpdateResult ApplyChange(IQueryable<Order> orders, string orderId, OrderStatus status,
        string actor, string? detail, Dictionary<string, int>? consumed = null)
    {
        var utcNow = DateTime.UtcNow;
        var now = utcNow.AddHours(7);
        DateTime? deliveredAtUtc = status == OrderStatus.Delivered ? utcNow : null;
        if (status == OrderStatus.Cancelled)
        {
            // Old forms cannot silently restock prepared products.
            var reportedIds = consumed?.Keys.ToArray() ?? Array.Empty<string>();
            orders = orders.Where(o => o.Status == OrderStatus.Pending ||
                !o.Items.Any(line => line.StockDeducted && !reportedIds.Contains(line.ItemId)));
        }
        var updated = orders
            .Where(order => order.Id == orderId)
            .ExecuteUpdate(update => update
                .SetProperty(order => order.Status, status)
                .SetProperty(order => order.UpdatedAt, now)
                .SetProperty(order => order.DeliveredAtUtc, deliveredAtUtc));
        if (updated == 0)
            return OrderStatusUpdateResult.Unchanged;

        if (status == OrderStatus.Cancelled)
        {
            var lines = database.Orders.Where(order => order.Id == orderId)
                .SelectMany(order => order.Items)
                .Where(line => line.StockDeducted)
                .Select(line => new { line.ItemId, line.Quantity, line.Name })
                .ToList();

            var groups = lines.GroupBy(line => line.ItemId).OrderBy(group => group.Key).ToList();
            if (consumed != null && consumed.Keys.Except(groups.Select(g => g.Key)).Any())
                return OrderStatusUpdateResult.Unchanged;
            foreach (var group in groups)
            {
                var ordered = group.Sum(line => (long)line.Quantity);
                var used = consumed?.GetValueOrDefault(group.Key) ?? 0;
                if (used < 0 || used > ordered) return OrderStatusUpdateResult.Unchanged;
                var quantity = ordered - used;
                if (used > 0)
                    Log(orderId, actor, $"Đã dùng {used}/{ordered} phần {group.First().Name}, hoàn kho {quantity} phần.");
                if (quantity == 0) continue;
                var stockedItem = database.MenuItems.Where(item => item.Id == group.Key && item.StockQuantity != null);
                var restored = stockedItem.Where(item => item.StockQuantity <= int.MaxValue - quantity)
                    .ExecuteUpdate(update => update
                        .SetProperty(item => item.StockQuantity, item => (int?)(item.StockQuantity + quantity))
                        .SetProperty(item => item.IsSoldOut, false));
                if (restored == 0)
                {
                    if (stockedItem.Any()) return OrderStatusUpdateResult.StockLimitExceeded;
                    // A legacy deletion must not silently hide an inventory discrepancy
                    // or prevent a customer from cancelling a paid order.
                    Log(orderId, actor, $"Không thể hoàn kho {quantity} phần {group.First().Name}. Món đã xóa hoặc không còn theo dõi tồn kho. Cần đối chiếu thủ công.");
                }
            }
        }

        Log(orderId, actor, detail ?? status.Label(), status.ToString());
        return OrderStatusUpdateResult.Updated;
    }
}
