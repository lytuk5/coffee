using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

public sealed record RefundRow(string Id, string CustomerName, string CustomerPhone, int TotalAmount,
    long? BankTransferTransactionId, DateTime TransferConfirmedAtUtc, string? BankTransferBankCode,
    DateTime? OccurredUtc, string? Actor, string? Detail);
public sealed record ReviewOrder(string Id, OrderStatus Status, bool Paid, long? TransactionId);

public sealed record OperationsPage(string Tab, string Query, int Pending, long PendingAmount, int Waiting,
    int Refunded, int Resolved)
{
    public const int Size = 15;
    public int Page { get; private set; }
    public int Pages { get; private set; }
    public int Matches { get; private set; }
    public List<RefundRow> Refunds { get; internal set; } = [];
    public List<TransferReview> Reviews { get; internal set; } = [];
    public Dictionary<string, ReviewOrder> Orders { get; internal set; } = [];
    public Dictionary<string, long> SplitTotals { get; internal set; } = [];

    public static readonly IReadOnlyDictionary<string, string> Outcomes = new Dictionary<string, string>
    {
        ["duplicate"] = "Thông báo trùng hoặc đến muộn",
        ["matched"] = "Đã khớp với sao kê",
        ["returned"] = "Đã trả lại khoản chuyển nhầm hoặc dư",
        ["other"] = "Kết quả khác"
    };

    internal int Paginate(int matches, int requested)
    {
        Matches = matches;
        Pages = Math.Max(1, (int)Math.Ceiling(matches / (double)Size));
        Page = Math.Clamp(requested, 1, Pages);
        return (Page - 1) * Size;
    }
}
