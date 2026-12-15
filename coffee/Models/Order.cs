namespace CafeDuaHau.Models;

public enum OrderStatus
{
    Pending,    // Đã đặt
    Cancelled,  // Đã hủy
    Delivered,  // Đã giao hàng
    Preparing,
    Shipping
}

public static class OrderStatusDisplay
{
    public static string Label(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Đã đặt",
        OrderStatus.Cancelled => "Đã hủy",
        OrderStatus.Delivered => "Đã giao hàng",
        OrderStatus.Preparing => "Đang pha chế",
        OrderStatus.Shipping => "Đang giao hàng",
        _ => "Không xác định"
    };
}

public class OrderItem
{
    public string ItemId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public int Quantity { get; set; }
    public bool StockDeducted { get; set; }
    public string Note { get; set; } = "";
    public string? Size { get; set; }
}

public class Order
{
    public string Id { get; set; } = "";

    /// <summary>Mã trình duyệt đối với đơn đặt không đăng nhập.</summary>
    public string CustomerKey { get; set; } = "";

    public Guid? CustomerAccountId { get; set; }
    // A purchase made by staff earns points without transferring ownership.
    public Guid? AssistedCustomerId { get; set; }

    public string CustomerName { get; set; } = "";
    public string CustomerPhone { get; set; } = "";
    public string DeliveryAddress { get; set; } = "";
    public List<OrderItem> Items { get; set; } = new();
    public int TotalAmount { get; set; }
    public int LoyaltyDiscountPercent { get; set; }
    public int LoyaltyDiscountAmount { get; set; }
    public long LoyaltyOrdersUsed { get; set; }
    public string Note { get; set; } = "";
    public string PaymentMethod { get; set; } = "cash";
    public string? BankTransferRecipient { get; set; }
    public string? BankTransferAccountNumber { get; set; }
    public string? BankTransferBankCode { get; set; }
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
    public bool CanReorder => Status is OrderStatus.Cancelled or OrderStatus.Delivered;
    public DateTime CreatedAt { get; set; }
    public DateTime? CreatedAtUtc { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }

    public static int CalculateLoyaltyDiscount(int subtotal, int percent) =>
        (int)Math.Round(subtotal * (percent / 100m), MidpointRounding.AwayFromZero);
}
