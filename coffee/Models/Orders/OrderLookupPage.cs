namespace CafeDuaHau.Models;

// Item preferences, voucher and item notes are private to the owner or administrator.
// Never expose delivery instructions, a payment reference, a map pin or an owner key here.
public record LookupItem(string ItemId, string Name, string? Size, int Price, int Quantity,
    string? Preferences, string? ItemNote, int? OriginalPrice = null);
public record LookupOrder(string Code, OrderStatus Stage, string Status, string Origin, DateTime Placed, string? Name, string? Phone,
    string? Address, string? Payment, List<LookupItem> Items, int DeliveryFee, int Discount, int? Total, int? FreeShippingDiscount,
    OrderProgress? Progress, string? HistoryId, string? CancellationNotice, string? Voucher,
    int? LoyaltyAmount = null, int LoyaltyPercent = 0);
public record OrderLookupPage(List<LookupOrder> Orders, int Total, int Page, int Pages, string? Cursor,
    IReadOnlyDictionary<string, string> Images);

// Views share these labels so a paused or reported payment never looks payable in a lookup.
public sealed record OrderProgress(string Label, string? TransferNotice)
{
    public static OrderProgress For(Order order, DateTime utcNow, bool paymentAvailable)
    {
        var label = order.CancellationPending ? "Chờ duyệt hủy" : order.Status.Label();
        if (order.TransferConfirmedAtUtc.HasValue && !order.BankTransferDemo)
            return new(label, order.Status != OrderStatus.Cancelled
                ? "Quán đã nhận tiền chuyển khoản."
                : order.RefundRecorded ? "Quán đã xác nhận hoàn tiền." : "Quán đã nhận tiền cho đơn đã hủy. Chờ hoàn tiền.");
        if (!order.AwaitsTransfer)
            return new(label, null);
        if (order.TransferReportedAtUtc.HasValue)
            return new(order.CancellationPending ? "Chờ duyệt hủy" : "Chờ quán đối soát",
                "Đã báo chuyển khoản. Quán đang kiểm tra sao kê, vui lòng không chuyển lại.");
        if (order.CancellationPending)
            return new("Chờ duyệt hủy", "Tạm dừng thanh toán. Vui lòng không chuyển tiền trong lúc chờ duyệt hủy.");
        if (order.DeadlineUtc <= utcNow)
            return new("Hết hạn chuyển khoản", order.ManualTransfer
                ? "Mã QR đã hết hạn. Quán đang chờ đối chiếu sao kê. Vui lòng không chuyển thêm tiền."
                : "Đã hết hạn chuyển khoản. Hệ thống chờ đối soát thêm tối đa 5 phút. Vui lòng không chuyển tiền.");
        if (!paymentAvailable || order.BankTransferDemo)
            return new("Tạm dừng thanh toán", "Tạm dừng nhận chuyển khoản. Nếu đã trả tiền, hãy liên hệ cửa hàng.");
        return new("Chờ chuyển khoản", null);
    }
}
