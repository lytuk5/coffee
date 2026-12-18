namespace CafeDuaHau.Models;

public enum OrderStatus
{
    Pending,    // Đã đặt
    Cancelled,  // Đã hủy
    Delivered,  // Đã giao hàng
    Preparing,
    Shipping
}
