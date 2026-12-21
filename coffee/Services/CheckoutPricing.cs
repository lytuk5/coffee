using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

public static class CheckoutPricing
{
    public static string? Apply(CheckoutViewModel model, int subtotal, OnlineSettings settings,
        DeliveryRoutes routes, bool requireRoute)
    {
        model.DeliveryRate = settings.PricePerKm == 0 ? "Miễn phí giao hàng" :
            (settings.FreeKm > 0 ? $"Miễn phí {settings.FreeKm:0.##} km đầu, sau đó " : "") +
            $"{settings.PricePerKm.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}đ/km";
        if (settings.MaxKm > 0) model.DeliveryRate += $" · Tối đa {settings.MaxKm:0.##} km";
        model.ShopPin = settings.ShopPin;
        var quote = routes.Read(settings, model.CheckoutToken, model.Address, model.DeliveryPin, model.RouteToken);
        if (quote == null) model.RouteToken = null;
        model.RouteMeters = quote?.Meters;
        model.RouteRemainingMs = quote?.RemainingMs;
        model.QuotedFee = quote.HasValue ? settings.FeeFor(quote.Value.Meters) : 0;

        model.LoyaltyDiscountAmount = Order.CalculateLoyaltyDiscount(subtotal, model.QuotedLoyaltyPercent);
        var afterPoints = subtotal - model.LoyaltyDiscountAmount;
        model.Voucher = model.Voucher?.Trim();
        var valid = settings.Vouchers.TryGetValue(model.Voucher ?? "", out var percent);
        model.QuotedVoucher = Order.CalculateLoyaltyDiscount(afterPoints, percent);
        var total = (long)afterPoints - model.QuotedVoucher + model.QuotedFee;
        model.Total = (int)Math.Min(total, int.MaxValue);

        if (!settings.TakingOrders) return "Quán đang ngừng nhận đơn. Giỏ hàng của bạn vẫn được giữ.";
        model.InvalidVoucher = !string.IsNullOrEmpty(model.Voucher) && !valid;
        if (model.InvalidVoucher) return "Mã giảm giá không hợp lệ hoặc đã hết hiệu lực.";
        if (total > int.MaxValue) return "Đơn quá lớn. Vui lòng giảm số lượng.";
        return requireRoute && quote == null ? "Vui lòng kiểm tra địa chỉ và chờ hệ thống tính phí giao." : null;
    }
}
