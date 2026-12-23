using CafeDuaHau.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text.Json;

namespace CafeDuaHau.Services;

public sealed record RefundRecipient(string Bank, string Account, string Name)
{
    public bool Valid => QrBanks.All.Any(b => b.Code == Bank)
        && Account.Length is >= 3 and <= 19 && Account.All(char.IsAsciiDigit)
        && Name.Length is >= 2 and <= 100 && Name.Any(char.IsLetter)
        && Name.All(c => char.IsLetterOrDigit(c) || " .'-&".Contains(c));
}

public sealed record RefundInstruction(string OrderId, string Recipient, string Memo, DateTime? IssuedUtc,
    string? IssuedBy, string? SentBy, long? OutgoingId, string? OutgoingRef, bool ChangeRequested)
{
    public string Stage => ChangeRequested ? "correction" : SentBy != null || OutgoingId != null ? "sent" :
        IssuedUtc != null ? "issued" : "submitted";
}

public partial class OrderRepository
{
    private IQueryable<RefundInstruction> Instructions =>
        database.Database.SqlQueryRaw<RefundInstruction>("SELECT * FROM RefundInstructions");

    private IDataProtector RefundProtector(string id) =>
        protection!.CreateProtector("Coffee.Refund.v1", id);

    public RefundRecipient? ReadRecipient(RefundInstruction row)
    {
        try { return JsonSerializer.Deserialize<RefundRecipient>(RefundProtector(row.OrderId).Unprotect(row.Recipient)); }
        catch (CryptographicException) { return null; }
    }

    public Dictionary<string, RefundInstruction> RefundsFor(string[] ids) =>
        ids.Length == 0 ? [] : Instructions.Where(x => ids.Contains(x.OrderId)).ToDictionary(x => x.OrderId);

    private IQueryable<Order> Refundable => database.Orders.AsNoTracking().Where(o =>
        o.Status == OrderStatus.Cancelled && o.PaymentMethod == "transfer" && !o.BankTransferDemo
        && o.TransferConfirmedAtUtc != null && o.TotalAmount > 0);

    private bool AlreadyRefunded(string id) => database.Database.SqlQuery<int>(
        $"SELECT 1 AS [Value] FROM OrderEvents WHERE OrderId={id} AND IsRefund=1").Any();


    // The order lock serializes edits, issuance, manual confirmation and callbacks.
    public bool SubmitRefund(string id, OrderOwner owner, RefundRecipient recipient, string? revision = null)
    {
        if (!recipient.Valid) return false;
        using var tx = database.Database.BeginTransaction();
        if (ForOwner(owner).Where(o => o.Id == id && o.Status == OrderStatus.Cancelled &&
            o.PaymentMethod == "transfer" && !o.BankTransferDemo && o.TransferConfirmedAtUtc != null && o.TotalAmount > 0)
            .ExecuteUpdate(s => s.SetProperty(o => o.UpdatedAt, DateTime.UtcNow.AddHours(7))) != 1 ||
            AlreadyRefunded(id)) return false;
        var previous = Instructions.SingleOrDefault(r => r.OrderId == id);
        if (previous?.Memo != revision || previous?.IssuedUtc != null) return false;
        var data = RefundProtector(id).Protect(JsonSerializer.Serialize(recipient));
        // A changed destination invalidates every admin form rendered for the old one.
        var memo = "HT" + Convert.ToHexString(RandomNumberGenerator.GetBytes(9));
        if (previous == null)
            database.Database.ExecuteSqlInterpolated(
                $"INSERT INTO RefundInstructions(OrderId,Recipient,Memo) VALUES({id},{data},{memo})");
        else if (database.Database.ExecuteSqlInterpolated($"""
            UPDATE RefundInstructions SET Recipient={data}, Memo={memo}
            WHERE OrderId={id} AND Memo={revision} AND IssuedUtc IS NULL
            """) != 1) return false;
        Log(id, "Khách hàng", previous == null ? "Đã gửi tài khoản nhận hoàn tiền" :
            "Đã sửa tài khoản nhận hoàn tiền trước khi cấp QR", "Recipient");
        tx.Commit();
        return true;
    }

    // A saved QR may still exist outside the site. A correction after issuance
    // freezes it permanently here and requires separate statement verification.
    public bool RequestRefundCorrection(string id, OrderOwner owner)
    {
        if (!Exists(id, owner)) return false;
        using var tx = database.Database.BeginTransaction();
        if (!LockRefund(id) || AlreadyRefunded(id)) return false;
        if (database.Database.ExecuteSqlInterpolated($"""
            UPDATE RefundInstructions SET ChangeRequested=1
            WHERE OrderId={id} AND IssuedUtc IS NOT NULL AND ChangeRequested=0
                AND OutgoingId IS NULL AND SentBy IS NULL
            """) != 1) return false;
        Log(id, "Khách hàng", "Yêu cầu sửa tài khoản sau khi cấp QR. Dừng sử dụng QR cũ và kiểm tra sao kê.", "RefundAlert");
        tx.Commit();
        return true;
    }

    private IQueryable<TransferReview> OutgoingReviews =>
        database.Database.SqlQueryRaw<TransferReview>("SELECT * FROM TransferReviews WHERE IsOutgoing=1");

    public HashSet<string> BlockedRefunds(string[] ids) => ids.Length == 0 ? [] :
        OutgoingReviews.Where(r => r.OrderId != null && ids.Contains(r.OrderId) && r.ResolvedUtc == null)
            .Select(r => r.OrderId!).ToHashSet();

    public HashSet<string> ReviewedRefunds(string[] ids) => ids.Length == 0 ? [] :
        OutgoingReviews.Where(r => r.OrderId != null && ids.Contains(r.OrderId))
            .Select(r => r.OrderId!).ToHashSet();

    private bool LockRefund(string id) => Refundable.Where(o => o.Id == id)
        .ExecuteUpdate(s => s.SetProperty(o => o.UpdatedAt, DateTime.UtcNow.AddHours(7))) == 1;

    public (RefundRecipient Payee, string Memo, int Amount, string Payload)? IssueRefund(
        string id, string memo, int amount, string actor, bool reopen = false)
    {
        using var tx = database.Database.BeginTransaction();
        if (!LockRefund(id) || AlreadyRefunded(id) || !Refundable.Any(o => o.Id == id && o.TotalAmount == amount) ||
            OutgoingReviews.Any(r => r.OrderId == id)) return null;
        var row = Instructions.SingleOrDefault(r => r.OrderId == id && r.Memo == memo);
        if (row == null || row.ChangeRequested || row.IssuedUtc.HasValue != reopen || row.SentBy != null || row.OutgoingId != null ||
            (reopen && row.IssuedBy != actor) || ReadRecipient(row) is not { Valid: true } payee) return null;
        var target = new Order { Id = id, TotalAmount = amount, BankTransferBankCode = payee.Bank, BankTransferAccountNumber = payee.Account };
        if (BankQrReader.PaymentPayload(target, row.Memo) is not string payload) return null;
        if (!reopen && database.Database.ExecuteSqlInterpolated($"""
            UPDATE RefundInstructions SET IssuedUtc={DateTime.UtcNow}, IssuedBy={actor}
            WHERE OrderId={id} AND IssuedUtc IS NULL
            """) != 1) return null;
        Log(id, actor, reopen ? $"Xem lại QR hoàn tiền {row.Memo}" :
            $"Đã cấp QR hoàn tiền {row.Memo} · Chưa xác nhận chuyển", "RefundPending");
        tx.Commit();
        return (payee, row.Memo, amount, payload);
    }

    // The bank notification alone cannot prove the beneficiary.
    public bool MatchRefund(string memo, string? actor, long? outgoing = null, string? account = null,
        string? gateway = null, int amount = 0, DateTime? paidUtc = null, string? reference = null, bool ambiguous = false)
    {
        using var tx = database.Database.BeginTransaction();
        if (outgoing is long transaction)
        {
            LockTransfer(transaction);
            if (Instructions.Any(r => r.OutgoingId == transaction) ||
                OutgoingReviews.Any(r => r.TransactionId == transaction)) return true;
        }
        var id = Instructions.Where(r => r.Memo == memo).Select(r => r.OrderId).SingleOrDefault();
        if (id == null || !LockRefund(id)) return false;
        var row = Instructions.SingleOrDefault(r => r.OrderId == id && r.Memo == memo);
        if (row?.IssuedUtc == null) return false;
        var order = Refundable.Single(o => o.Id == id);
        var refunded = AlreadyRefunded(id);
        var blocked = OutgoingReviews.Any(r => r.OrderId == id && r.ResolvedUtc == null);
        if (actor != null)
        {
            if (refunded || row.ChangeRequested || blocked || database.Database.ExecuteSqlInterpolated($"""
                UPDATE RefundInstructions SET SentBy={actor} WHERE OrderId={id} AND SentBy IS NULL
                """) != 1) return false;
        }
        else
        {
            if (outgoing is not > 0) return false;
            string? problem = (refunded || row.OutgoingId != null) ? "Có thể hoàn trùng, kiểm tra sao kê" :
                row.ChangeRequested ? "Chuyển sau khi khách yêu cầu sửa tài khoản" :
                ambiguous ? "Nhiều mã hoàn trong một giao dịch" :
                account != order.BankTransferAccountNumber || !QrBanks.Matches(order.BankTransferBankCode, gateway)
                    ? "Sai tài khoản hoặc ngân hàng chuyển hoàn" :
                paidUtc == null || paidUtc < row.IssuedUtc.Value.AddSeconds(-1) || paidUtc > DateTime.UtcNow.AddMinutes(2)
                    ? "Thời điểm chuyển hoàn không hợp lệ" :
                amount < order.TotalAmount ? "Hoàn thiếu tiền" :
                amount > order.TotalAmount ? "Hoàn thừa tiền" :
                blocked ? "Có giao dịch hoàn khác đang đối soát" : null;
            if (problem != null)
            {
                QueueOutgoingReview(id, outgoing.Value, amount, order.TotalAmount, problem);
                tx.Commit();
                return true;
            }
            var receipt = reference is { Length: > 0 and <= 128 } && !reference.Any(char.IsControl)
                ? reference : $"SePay OUT {outgoing}";
            if (database.Database.ExecuteSqlInterpolated($"""
                UPDATE RefundInstructions SET OutgoingId={outgoing}, OutgoingRef={receipt}
                WHERE OrderId={id} AND OutgoingId IS NULL
                """) != 1) return false;
        }
        var current = Instructions.Single(r => r.OrderId == id);
        Log(id, actor ?? "SePay", actor != null ? "Đã kiểm tra người nhận và xác nhận chuyển tiền" :
            $"Khớp tiền ra SePay #{outgoing}", actor != null ? "RefundPending" : "Matched");
        if (current.SentBy != null && current.OutgoingRef != null &&
            !ConfirmRefund(id, current.SentBy, current.OutgoingRef, order.TotalAmount))
        {
            QueueOutgoingReview(id, current.OutgoingId!.Value, order.TotalAmount, order.TotalAmount, "Mã biên lai hoàn đã được sử dụng");
        }
        tx.Commit();
        return true;
    }

    private void QueueOutgoingReview(string id, long transaction, int amount, int expected, string reason)
    {
        database.Database.ExecuteSqlInterpolated($"""
            INSERT INTO TransferReviews(TransactionId,OrderId,Amount,Expected,Reason,IsOutgoing)
            VALUES({transaction},{id},{amount},{expected},{reason},1)
            """);
        Log(id, "SePay", $"{reason} · #{transaction} · Đã chuyển {amount:N0}đ · Cần hoàn {expected:N0}đ", "RefundAlert");
    }
}
