using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public static class MemberSpending
{
    // Refunds cover a whole order. Never subtract one twice when an order is also cancelled.
    public static IQueryable<Order> Delivered(CafeDbContext database) =>
        database.Orders.AsNoTracking().IgnoreAutoIncludes().Where(o => o.Status == OrderStatus.Delivered &&
            !database.OrderEvents.Any(e => e.OrderId == o.Id && e.IsRefund));

    public static IQueryable<Order> ForMember(CafeDbContext database, Guid id) =>
        Delivered(database).Where(o => o.CustomerAccountId == id || o.AssistedCustomerId == id);
}
