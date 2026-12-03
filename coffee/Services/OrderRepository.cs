using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public enum OrderStatusUpdateResult
{
    Unchanged,
    Updated,
    StockLimitExceeded
}

public class OrderRepository(CafeDbContext database)
{
    public static DateTime VietnamToday => DateTime.UtcNow.AddHours(7).Date;

    public bool Exists(string orderId, Guid customerId) =>
        database.Orders.Any(order => order.Id == orderId && order.CustomerAccountId == customerId);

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

    public (List<Order> Orders, int Page, int PageCount) GetByCustomer(Guid customerId, int page) =>
        GetPage(database.Orders.AsNoTracking().Where(order => order.CustomerAccountId == customerId), page);

    public (List<Order> Orders, int Page, int PageCount) GetAll(string? keyword, int page)
    {
        var orders = database.Orders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            var orderCode = term.TrimStart('#');
            orders = orders.Where(order =>
                (orderCode.Length > 0 && order.Id.Contains(orderCode)) ||
                order.CustomerName.Contains(term) ||
                order.CustomerPhone.Contains(term) ||
                (order.CustomerAccountId.HasValue && database.CustomerAccounts.Any(customer =>
                    customer.Id == order.CustomerAccountId && customer.UserName.Contains(term))));
        }

        return GetPage(orders, page);
    }

    private static (List<Order> Orders, int Page, int PageCount) GetPage(IQueryable<Order> orders, int page)
    {
        const int pageSize = 20;
        var pageCount = Math.Max(1, (int)Math.Ceiling(orders.Count() / (double)pageSize));
        page = Math.Clamp(page, 1, pageCount);
        var results = orders.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return (results, page, pageCount);
    }

    public (long OrdersToReset, int DiscountPercent) GetLoyaltyOffer(Guid? customerId)
    {
        if (!customerId.HasValue)
            return default;

        var rule = database.LoyaltySettings.AsNoTracking().Single();
        if (rule.DiscountPercent == 0)
            return default;

        var balance = database.Orders
            .Where(order => order.CustomerAccountId == customerId && order.Status != OrderStatus.Cancelled)
            .GroupBy(order => order.CustomerAccountId)
            .Select(orders => orders.Sum(order => order.LoyaltyOrdersUsed > 0
                ? -order.LoyaltyOrdersUsed
                : order.Status == OrderStatus.Delivered ? 1L : 0L))
            .SingleOrDefault();
        return balance >= rule.RequiredOrders ? (balance, rule.DiscountPercent) : default;
    }

    public (string? UnavailableItem, bool DiscountChanged, bool MenuChanged) Add(Order order, int quotedDiscountPercent)
    {
        using var transaction = database.Database.BeginTransaction();
        if (order.CustomerAccountId is Guid customerId)
        {
            // Serialize checkouts for this account until its reward reservation commits.
            var resource = $"LoyaltyCheckout:{customerId:N}";
            database.Database.ExecuteSqlInterpolated($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction';
                IF @result < 0 THROW 50001, 'Could not acquire the customer checkout lock.', 1;
                """);
            if (Exists(order.Id, customerId))
                return (null, false, false);
        }

        var offer = GetLoyaltyOffer(order.CustomerAccountId);
        if (offer.DiscountPercent != quotedDiscountPercent)
            return (null, true, false);

        order.LoyaltyOrdersUsed = offer.OrdersToReset;
        order.LoyaltyDiscountPercent = offer.DiscountPercent;
        order.LoyaltyDiscountAmount = Order.CalculateLoyaltyDiscount(order.TotalAmount, offer.DiscountPercent);
        order.TotalAmount -= order.LoyaltyDiscountAmount;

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
                if (current.GetUnitPrice(line.Size) != line.Price)
                    return (null, false, true);

                line.StockDeducted = current.StockQuantity.HasValue;
            }
        }

        database.Orders.Add(order);
        database.SaveChanges();
        transaction.Commit();
        return (null, false, false);
    }

    public OrderStatusUpdateResult Cancel(string orderId, Guid customerId) =>
        UpdatePendingOrder(orderId, OrderStatus.Cancelled, customerId);

    public OrderStatusUpdateResult SetStatus(string orderId, OrderStatus status) =>
        status is OrderStatus.Cancelled or OrderStatus.Delivered
            ? UpdatePendingOrder(orderId, status)
            : OrderStatusUpdateResult.Unchanged;

    private OrderStatusUpdateResult UpdatePendingOrder(string orderId, OrderStatus status, Guid? customerId = null)
    {
        using var transaction = database.Database.BeginTransaction();
        var utcNow = DateTime.UtcNow;
        var now = utcNow.ToLocalTime();
        DateTime? deliveredAtUtc = status == OrderStatus.Delivered ? utcNow : null;
        var updated = database.Orders
            .Where(order => order.Id == orderId && order.Status == OrderStatus.Pending &&
                (!customerId.HasValue || order.CustomerAccountId == customerId))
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
                .Select(line => new { line.ItemId, line.Quantity })
                .ToList();

            foreach (var group in lines.GroupBy(line => line.ItemId).OrderBy(group => group.Key))
            {
                var quantity = group.Sum(line => (long)line.Quantity);
                var stockedItem = database.MenuItems.Where(item => item.Id == group.Key && item.StockQuantity != null);
                var restored = stockedItem.Where(item => item.StockQuantity <= int.MaxValue - quantity)
                    .ExecuteUpdate(update => update
                        .SetProperty(item => item.StockQuantity, item => (int?)(item.StockQuantity + quantity))
                        .SetProperty(item => item.IsSoldOut, false));
                if (restored == 0 && stockedItem.Any())
                {
                    transaction.Rollback();
                    return OrderStatusUpdateResult.StockLimitExceeded;
                }
            }
        }

        transaction.Commit();
        return OrderStatusUpdateResult.Updated;
    }
}
