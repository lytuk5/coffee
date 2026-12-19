using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CafeDuaHau.Models;

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    [Display(Name = "Tên người nhận")]
    [StringLength(100, ErrorMessage = "{0} tối đa {1} ký tự.")]
    public string RecipientName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại không hợp lệ (VD: 0912345678).")]
    [Display(Name = "Số điện thoại")]
    public string RecipientPhone { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng.")]
    [Display(Name = "Địa chỉ nhận hàng")]
    [StringLength(400, ErrorMessage = "{0} tối đa {1} ký tự.")]
    public string Address { get; set; } = "";

    [Display(Name = "Ghi chú cho đơn hàng")]
    [StringLength(500, ErrorMessage = "{0} tối đa {1} ký tự.")]
    public string? Note { get; set; }

    [Display(Name = "Phương thức thanh toán")]
    public string PaymentMethod { get; set; } = "cash";

    [StringLength(64, ErrorMessage = "Tên đăng nhập tối đa 64 ký tự.")]
    public string? PointsUserName { get; set; }
    public int QuotedLoyaltyPercent { get; set; }
    public string? Voucher { get; set; }
    public string? DeliveryPin { get; set; }
    [BindNever] public string? ShopPin { get; set; }
    public string? RouteToken { get; set; }
    [BindNever] public int? RouteRemainingMs { get; set; }
    [BindNever] public string DeliveryRate { get; set; } = "";
    [BindNever] public int? RouteMeters { get; set; }
    public int QuotedFee { get; set; }
    public int QuotedVoucher { get; set; }
    [BindNever] public List<SavedAddress> Addresses { get; set; } = [];
    public Guid CheckoutToken { get; set; }

    // Chỉ để hiển thị lại, không nhận từ form
    [BindNever] public List<CartItem> Items { get; set; } = new();
    [BindNever] public int Total { get; set; }
    [BindNever] public int LoyaltyDiscountAmount { get; set; }
    [BindNever] public bool TransferConfigured { get; set; }
    [BindNever] public bool TransferAvailable { get; set; }
    [BindNever] public bool HasQr { get; set; }
}
