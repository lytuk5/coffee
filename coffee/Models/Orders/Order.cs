namespace CafeDuaHau.Models;

public class Order
{
    public string Id { get; set; } = "";

    /// <summary>Mã trình duyệt đối với đơn đặt không đăng nhập.</summary>
    public string CustomerKey { get; set; } = "";

    public Guid? CustomerAccountId { get; set; }
    // Null marks historical orders whose origin cannot be established.
    public bool? CreatedByStaff { get; set; }
    public static string OriginLabel(bool? staff, Guid? assisted, Guid? member) =>
        staff == true || assisted.HasValue ? "Quán đặt hộ" :
        staff == false || member.HasValue ? "Khách tự đặt" : "Đơn cũ chưa rõ nguồn";

    // A purchase made by staff earns points without transferring ownership.
    public Guid? AssistedCustomerId { get; set; }

    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string DeliveryAddress { get; set; } = "";
    public List<OrderItem> Items { get; set; } = new();
    public string? DeliveryPin { get; set; }
    public int? RouteMeters { get; set; }
    public string? Zone { get; set; }
    public int DeliveryFee { get; set; }
    public string? Voucher { get; set; }
    // Null for other vouchers, zero when the selected route was already free.
    public int? FreeShippingDiscount { get; set; }
    public int VoucherDiscount { get; set; }
    public int TotalAmount { get; set; }
    public int LoyaltyDiscountPercent { get; set; }
    public int LoyaltyDiscountAmount { get; set; }
    public long LoyaltyOrdersUsed { get; set; }
    public string Note { get; set; } = "";
    public string PaymentMethod { get; set; } = "cash";
    public string? BankTransferRecipient { get; set; }
    public string? BankTransferAccountNumber { get; set; }
    public string? BankTransferBankCode { get; set; }
    public DateTime? TransferReportedAtUtc { get; set; }
    public bool ManualTransfer { get; set; }
    public bool BankTransferDemo { get; set; }
    public string BankTransferReference => BankTransferBankCode is null ? $"DH-{Id}" : $"DH{Id}";
    public long? BankTransferTransactionId { get; set; }
    public DateTime? TransferConfirmedAtUtc { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool RefundRecorded { get; set; }
    public const int PaymentMinutes = 15;
    public DateTime DeadlineUtc => (CreatedAtUtc ?? CreatedAt.AddHours(-7)).AddMinutes(PaymentMinutes);
    public bool AwaitsTransfer => Status == OrderStatus.Pending && PaymentMethod == "transfer" && !TransferConfirmedAtUtc.HasValue;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public const int CancellationMinutes = 5;
    public DateTime DirectCancelUntilUtc => (CreatedAtUtc ?? CreatedAt.AddHours(-7)).AddMinutes(CancellationMinutes);
    public Guid? CancellationRequestId { get; set; }
    public DateTime? CancellationRequestedUtc { get; set; }
    public DateTime? CancellationDeniedUtc { get; set; }
    public bool CancellationPending => CancellationRequestId.HasValue && !CancellationDeniedUtc.HasValue && !CanReorder;
    public bool CanReorder => Status is OrderStatus.Cancelled or OrderStatus.Delivered;
    public DateTime CreatedAt { get; set; }
    public DateTime? CreatedAtUtc { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }

    public static int CalculateLoyaltyDiscount(int subtotal, int percent) =>
        (int)Math.Round(subtotal * (percent / 100m), MidpointRounding.AwayFromZero);
}
