using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public sealed record OrderEvent(string OrderId, DateTime OccurredUtc, string Actor, string Detail, bool IsRefund);
public sealed record TransferReview(long TransactionId, string? OrderId, int Amount, int? Expected,
    string Reason, DateTime ReceivedUtc, string? Resolution, DateTime? ResolvedUtc, string? ResolvedBy);
public sealed record OperationsPage(List<Order> Refunds, List<TransferReview> Reviews, int Page, bool More)
{
    public Dictionary<string, long> SplitTotals { get; init; } = [];
}

public partial class OrderRepository
{
    public static readonly IReadOnlyDictionary<string, string> IncidentTypes =
        new Dictionary<string, string>
        {
            ["contact"] = "Không liên lạc được với người nhận",
            ["address"] = "Đề nghị đổi địa chỉ, chờ xác nhận phí và giờ giao",
            ["refused"] = "Khách từ chối nhận COD",
            ["retry"] = "Hẹn giao lại",
            ["refund"] = "Đề nghị đối soát để hoàn tiền",
            ["missing"] = "Thiếu món",
            ["spill"] = "Đổ món",
            ["resolved"] = "Đã xử lý sự cố"
        };

    public bool RecordIncident(string id, string? kind, string? note, string? itemId, int? quantity, string actor)
    {
        note = note?.Trim();
        if (kind == null || !IncidentTypes.TryGetValue(kind, out var label) ||
            string.IsNullOrEmpty(note) || note.Length > 240) return false;
        var order = database.Orders.AsNoTracking().SingleOrDefault(o => o.Id == id);
        if (order == null || (kind == "refused" && order.PaymentMethod != "cash")) return false;
        if (kind is "missing" or "spill")
        {
            var items = order.Items.Where(i => i.ItemId == itemId).ToList();
            if (quantity is not > 0 || quantity > items.Sum(i => i.Quantity)) return false;
            label += $" · {items[0].Name} × {quantity}";
        }
        var detail = $"{label} — {note}";
        if (detail.Length > 512) return false;
        Log(id, actor, detail);
        return true;
    }

    private void Log(string id, string actor, string detail) =>
        database.Database.ExecuteSqlInterpolated(
            $"INSERT INTO OrderEvents(OrderId,Actor,Detail) VALUES({id},{actor},{detail})");

    public List<OrderEvent> History(string id) => database.Database.SqlQuery<OrderEvent>($"""
        SELECT OrderId, OccurredUtc, Actor, Detail, IsRefund FROM OrderEvents WHERE OrderId={id}
        """).OrderByDescending(e => e.OccurredUtc).ToList();

    public void RecordBankTransfer(string? id, string account, int amount, long transactionId, string? gateway, DateTime? paidUtc)
    {
        using var tx = database.Database.BeginTransaction();
        var key = $"SePay:{transactionId}";
        database.Database.ExecuteSqlInterpolated($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource={key}, @LockMode='Exclusive', @LockOwner='Transaction';
            IF @result < 0 THROW 50002, 'Cannot lock transfer.', 1;
            """);
        if (database.Orders.Any(o => o.BankTransferTransactionId == transactionId) ||
            database.Database.SqlQuery<long>($"SELECT TransactionId AS [Value] FROM TransferReviews WHERE TransactionId={transactionId}").Any()) return;

        // Lock before checking the deadline, including when the expiry worker is running.
        var order = id == null ? null : database.Database.SqlQuery<PaymentRow>($"""
            SELECT TotalAmount, PaymentMethod, BankTransferBankCode, BankTransferAccountNumber, BankTransferDemo,
                BankTransferTransactionId, TransferConfirmedAtUtc, Status,
                COALESCE(CreatedAtUtc, DATEADD(hour,-7,CreatedAt)) AS PlacedUtc
            FROM Orders WITH (UPDLOCK) WHERE Id={id}
            """).SingleOrDefault();
        string? reason = order switch
        {
            null => "Không xác định được đơn hàng",
            { PaymentMethod: not "transfer" } or { BankTransferDemo: true } => "Không phải đơn chuyển khoản thật",
            { BankTransferTransactionId: not null } => "Đơn đã có giao dịch khác",
            // A delayed notification and a second payment are indistinguishable after manual confirmation.
            { TransferConfirmedAtUtc: not null } => "Đơn đã xác nhận thủ công. Đối chiếu sao kê để phân biệt thông báo trễ và chuyển thêm.",
            _ when paidUtc == null || paidUtc > DateTime.UtcNow.AddMinutes(2) ||
                paidUtc <= order.PlacedUtc.AddSeconds(-1) => "Thời điểm giao dịch không hợp lệ",
            _ when !QrBanks.Matches(order.BankTransferBankCode, gateway) => "Sai ngân hàng nhận",
            _ when order.BankTransferAccountNumber != account => "Sai tài khoản nhận",
            _ when order.TotalAmount != amount => "Sai số tiền",
            _ => null
        };
        void QueueReview(string reason)
        {
            database.Database.ExecuteSqlInterpolated($"""
                IF NOT EXISTS (SELECT 1 FROM TransferReviews WHERE TransactionId={transactionId})
                    INSERT INTO TransferReviews(TransactionId,OrderId,Amount,Expected,Reason)
                    VALUES({transactionId},{id},{amount},{order?.TotalAmount},{reason})
                """);
            tx.Commit();
        }
        if (reason != null)
        {
            QueueReview(reason);
            return;
        }

        var paid = paidUtc!.Value;
        if (order!.Status == OrderStatus.Pending && order.TransferConfirmedAtUtc == null &&
            order.PlacedUtc.AddMinutes(Order.PaymentMinutes) <= paid)
        {
            // Keep the transaction lock while undoing any partial stock restoration.
            database.Database.ExecuteSqlRaw("SAVE TRANSACTION BeforeExpiry");
            var released = ApplyChange(AwaitingTransfer(database.Orders), id!, OrderStatus.Cancelled, "Hệ thống",
                "Đã hủy do quá hạn chuyển khoản");
            if (released == OrderStatusUpdateResult.StockLimitExceeded)
            {
                database.Database.ExecuteSqlRaw("ROLLBACK TRANSACTION BeforeExpiry");
                QueueReview("Thanh toán trễ, vượt giới hạn hoàn tồn kho");
                return;
            }
            if (released != OrderStatusUpdateResult.Updated)
                throw new InvalidOperationException("Cannot release expired reservation.");
        }
        database.Orders.Where(o => o.Id == id).ExecuteUpdate(update => update
            .SetProperty(o => o.BankTransferTransactionId, transactionId)
            .SetProperty(o => o.TransferConfirmedAtUtc, o => o.TransferConfirmedAtUtc ?? paid));
        Log(id!, "SePay", $"Ghi nhận giao dịch #{transactionId} · {amount:N0} đ");
        tx.Commit();
    }

    private sealed record PaymentRow(int TotalAmount, string PaymentMethod, string? BankTransferBankCode, string? BankTransferAccountNumber,
        bool BankTransferDemo, long? BankTransferTransactionId, DateTime? TransferConfirmedAtUtc,
        OrderStatus Status, DateTime PlacedUtc);

    public OperationsPage Operations(int page)
    {
        const int size = 20;
        var offset = (page - 1) * size;
        var refunds = database.Orders.AsNoTracking().Where(o => o.Status == OrderStatus.Cancelled &&
            o.PaymentMethod == "transfer" && !o.BankTransferDemo && o.TransferConfirmedAtUtc != null &&
            !database.Database.SqlQueryRaw<string>("SELECT OrderId AS [Value] FROM OrderEvents WHERE IsRefund=1").Contains(o.Id))
            .OrderBy(o => o.TransferConfirmedAtUtc).ThenBy(o => o.Id).Skip(offset).Take(size + 1).ToList();
        var reviews = database.Database.SqlQueryRaw<TransferReview>("SELECT * FROM TransferReviews")
            .OrderBy(r => r.ResolvedUtc != null).ThenByDescending(r => r.ReceivedUtc).ThenBy(r => r.TransactionId)
            .Skip(offset).Take(size + 1).ToList();
        var ids = reviews.Take(size).Where(r => r.OrderId != null).Select(r => r.OrderId!).Distinct().ToArray();
        // Include other pages, but never count wrong-account or ambiguous transfers.
        var totals = database.Database.SqlQueryRaw<TransferReview>("SELECT * FROM TransferReviews")
            .Where(r => r.OrderId != null && ids.Contains(r.OrderId) && r.Reason == "Sai số tiền" && r.ResolvedUtc == null)
            .GroupBy(r => r.OrderId!).Where(g => g.Count() > 1)
            .Select(g => new { Id = g.Key, Amount = g.Sum(r => (long)r.Amount) })
            .ToDictionary(g => g.Id, g => g.Amount);
        return new(refunds.Take(size).ToList(), reviews.Take(size).ToList(), page, refunds.Count > size || reviews.Count > size)
            { SplitTotals = totals };
    }

    public bool ConfirmRefund(string id, string actor, string reference)
    {
        var detail = $"Đã hoàn tiền · {reference}";
        return database.Database.ExecuteSqlInterpolated($"""
            INSERT INTO OrderEvents(OrderId,Actor,Detail,IsRefund)
            SELECT Id,{actor},{detail},1 FROM Orders WITH (UPDLOCK)
            WHERE Id={id} AND Status=1 AND PaymentMethod=N'transfer' AND BankTransferDemo=0
            AND TransferConfirmedAtUtc IS NOT NULL
            AND NOT EXISTS (SELECT 1 FROM OrderEvents WITH (UPDLOCK,HOLDLOCK) WHERE OrderId={id} AND IsRefund=1)
            """) == 1;
    }

    public bool Resolve(long transactionId, string actor, string resolution) =>
        database.Database.ExecuteSqlInterpolated($"""
            UPDATE TransferReviews SET Resolution={resolution}, ResolvedBy={actor}, ResolvedUtc=SYSUTCDATETIME()
            WHERE TransactionId={transactionId} AND ResolvedUtc IS NULL
            """) == 1;
}