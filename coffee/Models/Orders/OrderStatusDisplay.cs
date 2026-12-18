namespace CafeDuaHau.Models;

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
