using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

public static class CheckoutPricing
{
    public static string RateDescription(OnlineSettings settings)
    {
        var description = settings.PricePerKm == 0 ? "Miễn phí giao hàng" :
            (settings.FreeKm > 0 ? $"Miễn phí {settings.FreeKm:0.##} km đầu, sau đó " : "") +
            $"{settings.PricePerKm.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))}đ/km";
        if (settings.MaxKm > 0) description += $" · Tối đa {settings.MaxKm:0.##} km";
        return description;
    }

    internal readonly record struct Discounts(int Points, int Voucher, int ExtraSavings);

    internal static Discounts Calculate(int subtotal, int loyaltyPercent, int voucherPercent, bool skipLoyalty)
    {
        var points = Order.CalculateLoyaltyDiscount(subtotal, loyaltyPercent);
        var withoutPoints = Order.CalculateLoyaltyDiscount(subtotal, voucherPercent);
        var withPoints = Order.CalculateLoyaltyDiscount(subtotal - points, voucherPercent);
        // Compare rounded final amounts. A voucher can absorb the entire reward.
        var savings = points + withPoints - withoutPoints;
        return skipLoyalty || savings <= 0
            ? new(0, withoutPoints, savings)
            : new(points, withPoints, savings);
    }

    public static string? Apply(CheckoutViewModel model, int subtotal, OnlineSettings settings,
        DeliveryRoutes routes, bool requireRoute)
    {
        model.DeliveryRate = RateDescription(settings);
        model.ShopPin = settings.ShopPin;
        var quote = routes.Read(settings, model.CheckoutToken, model.Address, model.DeliveryPin, model.RouteToken);
        if (quote == null) model.RouteToken = null;
        model.RouteMeters = quote?.Meters;
        model.RouteRemainingMs = quote?.RemainingMs;
        model.QuotedFee = quote.HasValue ? settings.FeeFor(quote.Value.Meters) : 0;

        model.Voucher = model.Voucher?.Trim();
        var visible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var vouchers = settings.ReadVouchers(visible);
        var fee = model.QuotedFee;
        var loyalty = model.AvailableLoyaltyPercent;
        model.Offers = vouchers.Where(pair => visible.Contains(pair.Key))
            .Select(pair =>
            {
                var offer = Calculate(subtotal, loyalty, pair.Value ?? 0, model.SkipLoyalty);
                var payable = (long)subtotal - offer.Points - offer.Voucher + (pair.Value.HasValue ? fee : 0);
                return new CheckoutOffer(pair.Key, pair.Value, pair.Value.HasValue ? offer.Voucher : fee,
                    payable <= int.MaxValue ? (int)payable : null);
            }).ToList();
        var valid = vouchers.TryGetValue(model.Voucher ?? "", out var percent);
        var discounts = Calculate(subtotal, loyalty, percent ?? 0, model.SkipLoyalty);
        model.AvailableLoyaltySavings = discounts.ExtraSavings;
        model.LoyaltyDiscountAmount = discounts.Points;
        model.QuotedLoyaltyPercent = discounts.Points > 0 ? loyalty : 0;
        model.QuotedLoyaltyCost = discounts.Points > 0 ? model.AvailableLoyaltyCost : 0;
        model.FreeShippingDiscount = valid && percent == null ? fee : null;
        if (model.FreeShippingDiscount.HasValue) model.QuotedFee = 0;
        model.QuotedVoucher = discounts.Voucher;
        model.InvalidVoucher = !string.IsNullOrEmpty(model.Voucher) && !valid;
        var total = (long)subtotal - discounts.Points - model.QuotedVoucher + model.QuotedFee;
        model.Total = (int)Math.Min(total, int.MaxValue);

        if (!settings.TakingOrders) return "Quán đang ngừng nhận đơn. Giỏ hàng của bạn vẫn được giữ.";
        if (model.InvalidVoucher) return "Mã giảm giá không hợp lệ hoặc đã hết hiệu lực.";
        if (total > int.MaxValue) return "Đơn quá lớn. Vui lòng giảm số lượng.";
        return requireRoute && quote == null ? "Vui lòng kiểm tra địa chỉ và chờ hệ thống tính phí giao." : null;
    }
}
