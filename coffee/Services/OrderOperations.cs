using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public sealed record OrderEvent(long Id, string OrderId, DateTime OccurredUtc, string Actor, string Detail, bool IsRefund, string? Kind);
public sealed record TransferReview(long TransactionId, string? OrderId, int Amount, int? Expected,
    string Reason, DateTime ReceivedUtc, string? Resolution, DateTime? ResolvedUtc, string? ResolvedBy, bool IsOutgoing);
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
        Log(id, actor, detail, "Incident");
        return true;
    }

    private void Log(string id, string actor, string detail, string kind = "Note") =>
        database.Database.ExecuteSqlInterpolated(
            $"INSERT INTO OrderEvents(OrderId,Actor,Detail,Kind) VALUES({id},{actor},{detail},{kind})");

    public List<OrderEvent> History(string id) => database.Database.SqlQuery<OrderEvent>($"""
        SELECT Id, OrderId, OccurredUtc, Actor, Detail, IsRefund, Kind FROM OrderEvents WHERE OrderId={id}
        """).OrderByDescending(e => e.OccurredUtc).ThenByDescending(e => e.Id).ToList();

    private void LockTransfer(long transactionId)
    {
        if (database.Database.ProviderName != "Microsoft.EntityFrameworkCore.SqlServer") return;
        var resource = $"SePay:{transactionId}";
        database.Database.ExecuteSqlInterpolated($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction';
            IF @result < 0 THROW 50002, 'Cannot lock transfer.', 1;
            """);
    }

    public void RecordBankTransfer(string? id, string account, int amount, long transactionId, string? gateway, DateTime? paidUtc)
    {
        using var tx = database.Database.BeginTransaction();
        LockTransfer(transactionId);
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
        Log(id!, "SePay", $"Ghi nhận giao dịch #{transactionId} · {amount:N0} đ", "Matched");
        tx.Commit();
    }

    private sealed record PaymentRow(int TotalAmount, string PaymentMethod, string? BankTransferBankCode, string? BankTransferAccountNumber,
        bool BankTransferDemo, long? BankTransferTransactionId, DateTime? TransferConfirmedAtUtc,
        OrderStatus Status, DateTime PlacedUtc);

    public OperationsPage Operations(string? tab, string? q, int page)
    {
        // Only load the columns needed for the ledger, without delivery addresses or cart items.
        var refunds = database.Database.SqlQuery<RefundRow>($"""
            SELECT o.Id, o.CustomerName, o.CustomerPhone, o.TotalAmount, o.BankTransferTransactionId,
                   o.TransferConfirmedAtUtc, o.BankTransferBankCode, e.OccurredUtc, e.Actor, e.Detail
            FROM Orders o LEFT JOIN OrderEvents e ON e.OrderId=o.Id AND e.IsRefund=1
            WHERE o.Status={(int)OrderStatus.Cancelled} AND o.PaymentMethod='transfer'
              AND o.BankTransferDemo=0 AND o.TransferConfirmedAtUtc IS NOT NULL AND o.TotalAmount>0
            """);
        var reviews = database.Database.SqlQueryRaw<TransferReview>("SELECT * FROM TransferReviews");
        var refundCounts = refunds.GroupBy(r => r.OccurredUtc != null)
            .Select(g => new { Done = g.Key, Count = g.Count(), Total = g.Sum(r => (long)r.TotalAmount) }).ToList();
        var reviewCounts = reviews.GroupBy(r => r.ResolvedUtc != null)
            .Select(g => new { Done = g.Key, Count = g.Count() }).ToList();
        var pending = refundCounts.Find(r => !r.Done);
        var waiting = reviewCounts.Find(r => !r.Done)?.Count ?? 0;
        if (tab is not ("refunds" or "reviews" or "refunded" or "resolved"))
            tab = pending == null && waiting > 0 ? "reviews" : "refunds";

        var term = q?.Trim() ?? "";
        if (term.Length > 128) term = term[..128];
        var result = new OperationsPage(tab, term, pending?.Count ?? 0, pending?.Total ?? 0, waiting,
            refundCounts.Find(r => r.Done)?.Count ?? 0, reviewCounts.Find(r => r.Done)?.Count ?? 0);
        var code = term.TrimStart('#').ToLowerInvariant();
        var upper = term.ToUpperInvariant();
        if (tab is "refunds" or "refunded")
        {
            refunds = tab == "refunds" ? refunds.Where(r => r.OccurredUtc == null) : refunds.Where(r => r.OccurredUtc != null);
            if (term.Length > 0)
                refunds = refunds.Where(r => (code != "" && r.Id.ToLower().Contains(code)) ||
                    r.CustomerName.ToUpper().Contains(upper) ||
                    (r.BankTransferTransactionId != null && r.BankTransferTransactionId.Value.ToString() == code) ||
                    (r.Detail != null && r.Detail.ToUpper().Contains(upper)));
            var skip = result.Paginate(refunds.Count(), page);
            result.Refunds = (tab == "refunds" ? refunds.OrderBy(r => r.TransferConfirmedAtUtc)
                    : refunds.OrderByDescending(r => r.OccurredUtc))
                .ThenBy(r => r.Id).Skip(skip).Take(OperationsPage.Size).ToList();
            return result;
        }

        var filtered = tab == "reviews" ? reviews.Where(r => r.ResolvedUtc == null) : reviews.Where(r => r.ResolvedUtc != null);
        if (term.Length > 0)
            filtered = filtered.Where(r => r.TransactionId.ToString() == code ||
                (code != "" && r.OrderId != null && r.OrderId.ToLower().Contains(code)) ||
                r.Reason.ToUpper().Contains(upper) || (r.Resolution != null && r.Resolution.ToUpper().Contains(upper)));
        var offset = result.Paginate(filtered.Count(), page);
        result.Reviews = (tab == "reviews" ? filtered.OrderBy(r => r.ReceivedUtc) : filtered.OrderByDescending(r => r.ResolvedUtc))
            .ThenBy(r => r.TransactionId).Skip(offset).Take(OperationsPage.Size).ToList();
        var ids = result.Reviews.Where(r => r.OrderId != null).Select(r => r.OrderId!).Distinct().ToArray();
        if (ids.Length == 0) return result;
        result.Orders = database.Orders.AsNoTracking().Where(o => ids.Contains(o.Id))
            .Select(o => new ReviewOrder(o.Id, o.Status, o.TransferConfirmedAtUtc != null, o.BankTransferTransactionId))
            .ToDictionary(o => o.Id);
        // Include all pages, excluding wrong-account notifications and closed cases.
        if (tab == "reviews")
            result.SplitTotals = reviews
                .Where(r => r.OrderId != null && ids.Contains(r.OrderId) && r.Reason == "Sai số tiền" && r.ResolvedUtc == null)
                .GroupBy(r => r.OrderId!).Where(g => g.Count() > 1)
                .Select(g => new { Id = g.Key, Amount = g.Sum(r => (long)r.Amount) })
                .ToDictionary(g => g.Id, g => g.Amount);
        return result;
    }

    public static bool CanRecordLateTransfer(Order order) =>
        order.Status == OrderStatus.Cancelled && order.PaymentMethod == "transfer" &&
        order.ManualTransfer && !order.BankTransferDemo && order.BankTransferTransactionId == null &&
        order.TransferConfirmedAtUtc == null && order.TotalAmount > 0;

    public bool RecordLateTransfer(string id, string actor, string? reference, int amount)
    {
        reference = reference?.Trim();
        if (amount <= 0 || string.IsNullOrEmpty(reference) || reference.Length > 128 ||
            reference.Any(char.IsControl) || !reference.Any(char.IsLetterOrDigit)) return false;

        using var tx = database.Database.BeginTransaction();
        // Recheck on the write. Never revive a cancelled order or replace an incoming webhook.
        var updated = database.Orders.Where(o => o.Id == id && o.Status == OrderStatus.Cancelled &&
            o.PaymentMethod == "transfer" && o.ManualTransfer && !o.BankTransferDemo &&
            o.BankTransferTransactionId == null && o.TransferConfirmedAtUtc == null && o.TotalAmount == amount)
            .ExecuteUpdate(set => set.SetProperty(o => o.TransferConfirmedAtUtc, DateTime.UtcNow));
        if (updated != 1) return false;

        // Reserve a distinct incoming statement reference across orders. On conflict the
        // transaction rolls back the confirmation too. Refund receipts remain separate.
        var code = string.Concat(reference.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        var detail = $"Đã nhận đủ tiền sau khi hủy · Mã giao dịch đến {code}";
        var logged = database.Database.ExecuteSqlInterpolated($"""
            INSERT INTO OrderEvents(OrderId,Actor,Detail,Kind)
            SELECT {id},{actor},{detail},'Matched'
            WHERE NOT EXISTS (SELECT 1 FROM OrderEvents WITH (UPDLOCK,HOLDLOCK)
                WHERE Detail={detail} OR (OrderId={id} AND IsRefund=1))
            AND NOT EXISTS (SELECT 1 FROM TransferReviews WHERE OrderId={id})
            """);
        if (logged != 1) return false;
        tx.Commit();
        return true;
    }

    public bool ConfirmRefund(string id, string actor, string reference, int amount)
    {
        if (amount <= 0 || string.IsNullOrWhiteSpace(reference) || reference.Length > 128) return false;
        var detail = $"Đã hoàn tiền · {reference.Trim()}";
        // A second admin may have submitted this order or reference while the form was open.
        return database.Database.ExecuteSqlInterpolated($"""
            INSERT INTO OrderEvents(OrderId,Actor,Detail,IsRefund,Kind)
            SELECT Id,{actor},{detail},1,'Refunded' FROM Orders WITH (UPDLOCK)
            WHERE Id={id} AND Status={(int)OrderStatus.Cancelled} AND PaymentMethod=N'transfer' AND BankTransferDemo=0
            AND TransferConfirmedAtUtc IS NOT NULL AND TotalAmount={amount}
            AND NOT EXISTS (SELECT 1 FROM TransferReviews WHERE OrderId={id} AND IsOutgoing=1 AND ResolvedUtc IS NULL)
            AND NOT EXISTS (SELECT 1 FROM OrderEvents WITH (UPDLOCK,HOLDLOCK)
                WHERE IsRefund=1 AND (OrderId={id} OR UPPER(Detail)=UPPER({detail})))
            """) == 1;
    }

    public bool Resolve(long transactionId, string actor, string resolution) =>
        database.Database.ExecuteSqlInterpolated($"""
            UPDATE TransferReviews SET Resolution={resolution}, ResolvedBy={actor}, ResolvedUtc=SYSUTCDATETIME()
            WHERE TransactionId={transactionId} AND ResolvedUtc IS NULL
            """) == 1;
}