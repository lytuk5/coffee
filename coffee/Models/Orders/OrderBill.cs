namespace CafeDuaHau.Models;

public sealed record OrderBill(long Subtotal, long? OriginalTotal, int LoyaltyAmount, int LoyaltyPercent,
    int VoucherDiscount, string? Voucher, int DeliveryFee, int? FreeShippingDiscount)
{
    public static OrderBill From(Order order) => Create(
        order.Items.Select(i => (i.OriginalPrice, i.Price, i.Quantity)), order.LoyaltyDiscountAmount,
        order.LoyaltyDiscountPercent, order.VoucherDiscount, order.Voucher, order.DeliveryFee, order.FreeShippingDiscount);

    public static OrderBill From(LookupOrder order) => Create(
        order.Items.Select(i => (i.OriginalPrice, i.Price, i.Quantity)), order.LoyaltyAmount ?? 0,
        order.LoyaltyPercent, order.Discount - (order.LoyaltyAmount ?? 0), order.Voucher, order.DeliveryFee, order.FreeShippingDiscount);

    private static OrderBill Create(IEnumerable<(int? Original, int Price, int Quantity)> items, int loyalty,
        int percent, int voucherDiscount, string? voucher, int fee, int? savedFee)
    {
        long subtotal = 0;
        long? original = 0;
        foreach (var item in items)
        {
            subtotal += (long)item.Price * item.Quantity;
            original += (long?)item.Original * item.Quantity;
        }
        return new(subtotal, original, loyalty, percent, voucherDiscount, voucher, fee, savedFee);
    }
}
