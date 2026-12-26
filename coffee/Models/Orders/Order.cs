namespace CafeDuaHau.Models;

public partial class Order
{
    public Order()
    {
        Id = CustomerKey = CustomerName = CustomerPhone = DeliveryAddress = Note = "";
        PaymentMethod = "cash";
        Status = OrderStatus.Pending;
    }

    // Null marks historical orders whose origin cannot be established.
    public static string OriginLabel(bool? staff, Guid? assisted, Guid? member) =>
        staff == true || assisted.HasValue ? "Quán đặt hộ" :
        staff == false || member.HasValue ? "Khách tự đặt" : "Đơn cũ chưa rõ nguồn";

    public string BankTransferReference => BankTransferBankCode is null ? $"DH-{Id}" : $"DH{Id}";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool RefundRecorded { get; set; }
    public const int PaymentMinutes = 15;
    public DateTime DeadlineUtc => (CreatedAtUtc ?? CreatedAt.AddHours(-7)).AddMinutes(PaymentMinutes);
    public bool AwaitsTransfer => Status == OrderStatus.Pending && PaymentMethod == "transfer" && !TransferConfirmedAtUtc.HasValue;
    public const int CancellationMinutes = 5;
    public DateTime DirectCancelUntilUtc => (CreatedAtUtc ?? CreatedAt.AddHours(-7)).AddMinutes(CancellationMinutes);
    public bool CancellationPending => CancellationRequestId.HasValue && !CancellationDeniedUtc.HasValue && !CanReorder;
    public bool CanReorder => Status is OrderStatus.Cancelled or OrderStatus.Delivered;

    public static int CalculateLoyaltyDiscount(int subtotal, int percent) =>
        (int)Math.Round(subtotal * (percent / 100m), MidpointRounding.AwayFromZero);
}
