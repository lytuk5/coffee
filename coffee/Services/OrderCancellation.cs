using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public partial class OrderRepository
{
    private static IQueryable<Order> ActiveOrders(IQueryable<Order> rows) =>
        rows.Where(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Preparing ||
                        o.Status == OrderStatus.Shipping);

    private static IQueryable<Order> PendingCancellations(IQueryable<Order> rows) =>
        ActiveOrders(rows).Where(o => o.CancellationRequestId != null && o.CancellationDeniedUtc == null);

    public OrderStatusUpdateResult Cancel(string id, OrderOwner owner, bool requestApproval, RefundRecipient? refund = null)
    {
        using var tx = database.Database.BeginTransaction();
        var eligible = ActiveOrders(ForOwner(owner)).Where(o => o.Id == id &&
            o.CancellationRequestId == null &&
            (o.CreatedAtUtc ?? o.CreatedAt.AddHours(-7)).AddMinutes(Order.CancellationMinutes) > DateTime.UtcNow);
        if (refund != null && (!refund.Valid || !eligible.Any(o => o.PaymentMethod == "transfer" &&
            !o.BankTransferDemo && o.TransferConfirmedAtUtc != null))) return OrderStatusUpdateResult.Unchanged;
        // Both updates enforce the deadline in SQL, including a stale approval form.
        var paid = eligible.Where(o => o.Status == OrderStatus.Pending &&
            o.PaymentMethod == "transfer" && o.TransferConfirmedAtUtc != null);
        var result = ApplyChange(paid, id, OrderStatus.Cancelled, "Khách hàng",
            "Khách hủy trong 5 phút đầu sau khi xác nhận chuyển khoản");
        if (result == OrderStatusUpdateResult.Updated)
        {
            if (refund != null) SaveRecipient(id, refund);
            tx.Commit();
            return OrderStatusUpdateResult.PaidCancellation;
        }
        if (result != OrderStatusUpdateResult.Unchanged) return result;

        if (!requestApproval)
        {
            var direct = eligible.Where(o => o.Status == OrderStatus.Pending && !o.ManualTransfer &&
                o.TransferConfirmedAtUtc == null && o.TransferReportedAtUtc == null);
            result = ApplyChange(direct, id, OrderStatus.Cancelled, "Khách hàng", "Khách hủy trong 5 phút đầu");
            if (result == OrderStatusUpdateResult.Updated) tx.Commit();
            return result;
        }

        var requestId = Guid.NewGuid();
        var changed = eligible.ExecuteUpdate(set => set
            .SetProperty(o => o.CancellationRequestId, requestId)
            .SetProperty(o => o.CancellationRequestedUtc, DateTime.UtcNow)
            .SetProperty(o => o.UpdatedAt, DateTime.UtcNow.AddHours(7)));
        if (changed != 1) return OrderStatusUpdateResult.Unchanged;
        if (refund != null) SaveRecipient(id, refund);
        Log(id, "Khách hàng", "Đã yêu cầu quán duyệt hủy đơn");
        tx.Commit();
        return OrderStatusUpdateResult.Requested;
    }

    public OrderStatusUpdateResult ReviewCancellation(string id, Guid requestId, bool approve,
        bool paid, bool reported, bool checkedStatement, string actor, Dictionary<string, int>? consumed = null)
    {
        var rows = PendingCancellations(database.Orders).Where(o => o.Id == id &&
            o.CancellationRequestId == requestId && o.TransferConfirmedAtUtc.HasValue == paid &&
            o.TransferReportedAtUtc.HasValue == reported);
        if (approve)
            return Change(rows.Where(o => !o.ManualTransfer || paid || checkedStatement),
                id, OrderStatus.Cancelled, actor, paid ? "Duyệt hủy đơn, cần hoàn tiền" : "Duyệt yêu cầu hủy đơn", consumed);

        using var tx = database.Database.BeginTransaction();
        var changed = rows.ExecuteUpdate(set => set
            .SetProperty(o => o.CancellationDeniedUtc, DateTime.UtcNow)
            .SetProperty(o => o.UpdatedAt, DateTime.UtcNow.AddHours(7)));
        if (changed != 1) return OrderStatusUpdateResult.Unchanged;
        Log(id, actor, "Quán từ chối yêu cầu hủy đơn");
        tx.Commit();
        return OrderStatusUpdateResult.Updated;
    }
}
