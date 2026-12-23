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
    string? IssuedBy, string? SentBy, long? OutgoingId, string? OutgoingRef);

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

    // Lock the order before accepting a destination. Never replace a submitted account.
    public bool SubmitRefund(string id, OrderOwner owner, RefundRecipient recipient)
    {
        if (!recipient.Valid) return false;
        using var tx = database.Database.BeginTransaction();
        if (ForOwner(owner).Where(o => o.Id == id && o.Status == OrderStatus.Cancelled &&
            o.PaymentMethod == "transfer" && !o.BankTransferDemo && o.TransferConfirmedAtUtc != null && o.TotalAmount > 0)
            .ExecuteUpdate(s => s.SetProperty(o => o.UpdatedAt, DateTime.UtcNow.AddHours(7))) != 1 ||
            AlreadyRefunded(id) || Instructions.Any(r => r.OrderId == id)) return false;
        SaveRecipient(id, recipient);
        tx.Commit();
        return true;
    }

    private void SaveRecipient(string id, RefundRecipient recipient)
    {
        var data = RefundProtector(id).Protect(JsonSerializer.Serialize(recipient));
        var memo = "HT" + Convert.ToHexString(RandomNumberGenerator.GetBytes(9));
        database.Database.ExecuteSqlInterpolated(
            $"INSERT INTO RefundInstructions(OrderId,Recipient,Memo) VALUES({id},{data},{memo})");
    }

    public (RefundRecipient Payee, string Memo, int Amount, string Payload)? IssueRefund(string id, string memo, int amount, string actor)
    {
        using var tx = database.Database.BeginTransaction();
        if (Refundable.Where(o => o.Id == id && o.TotalAmount == amount)
            .ExecuteUpdate(s => s.SetProperty(o => o.UpdatedAt, DateTime.UtcNow.AddHours(7))) != 1 || AlreadyRefunded(id)) return null;
        var row = Instructions.SingleOrDefault(r => r.OrderId == id && r.Memo == memo && r.IssuedUtc == null);
        if (row == null || ReadRecipient(row) is not { Valid: true } payee) return null;
        var target = new Order { Id = id, TotalAmount = amount, BankTransferBankCode = payee.Bank, BankTransferAccountNumber = payee.Account };
        if (BankQrReader.PaymentPayload(target, row.Memo) is not string payload) return null;
        if (database.Database.ExecuteSqlInterpolated($"""
            UPDATE RefundInstructions SET IssuedUtc={DateTime.UtcNow}, IssuedBy={actor}
            WHERE OrderId={id} AND IssuedUtc IS NULL
            """) != 1) return null;
        Log(id, actor, $"Đã cấp QR hoàn tiền {row.Memo} · Chưa xác nhận chuyển");
        tx.Commit();
        return (payee, row.Memo, amount, payload);
    }

    // Both signals are required. The bank notification alone cannot prove the beneficiary.
    public bool MatchRefund(string memo, string? actor, long? outgoing = null, string? account = null,
        string? gateway = null, int amount = 0, DateTime? paidUtc = null, string? reference = null)
    {
        using var tx = database.Database.BeginTransaction();
        var row = Instructions.SingleOrDefault(r => r.Memo == memo);
        if (row?.IssuedUtc == null) return false;
        var id = row.OrderId;
        if (Refundable.Where(o => o.Id == id).ExecuteUpdate(s => s.SetProperty(o => o.UpdatedAt,
            DateTime.UtcNow.AddHours(7))) != 1 || AlreadyRefunded(id)) return false;
        var order = Refundable.Single(o => o.Id == id);
        if (actor != null)
        {
            if (database.Database.ExecuteSqlInterpolated($"""
                UPDATE RefundInstructions SET SentBy={actor} WHERE OrderId={id} AND SentBy IS NULL
                """) != 1) return false;
        }
        else
        {
            if (outgoing is not > 0 || amount != order.TotalAmount || account != order.BankTransferAccountNumber ||
                !QrBanks.Matches(order.BankTransferBankCode, gateway) || paidUtc == null ||
                paidUtc < row.IssuedUtc.Value.AddSeconds(-1) || paidUtc > DateTime.UtcNow.AddMinutes(2) ||
                Instructions.Any(r => r.OutgoingId == outgoing)) return false;
            var receipt = reference is { Length: > 0 and <= 128 } && !reference.Any(char.IsControl)
                ? reference : $"SePay OUT {outgoing}";
            if (database.Database.ExecuteSqlInterpolated($"""
                UPDATE RefundInstructions SET OutgoingId={outgoing}, OutgoingRef={receipt}
                WHERE OrderId={id} AND OutgoingId IS NULL
                """) != 1) return false;
        }
        var current = Instructions.Single(r => r.OrderId == id);
        Log(id, actor ?? "SePay", actor != null ? "Đã kiểm tra người nhận và xác nhận chuyển tiền" : $"Khớp tiền ra SePay #{outgoing}");
        if (current.SentBy != null && current.OutgoingRef != null &&
            !ConfirmRefund(id, current.SentBy, current.OutgoingRef, order.TotalAmount)) return false;
        tx.Commit();
        return true;
    }
}
