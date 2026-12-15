using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CafeDuaHau.Models;

public class MenuIndexViewModel
{
    public const int PageSize = 18;
    public int TotalItems { get; set; }
    public string Sort { get; set; } = "popular";
    public string BannerTitle { get; set; } = "Tươi mát mỗi ngày, đậm đà vị tự nhiên";
    public string BannerIntro { get; set; } = "Trải nghiệm hương vị độc đáo từ cà phê phin mộc và dưa hấu tươi mát.";
    public List<Category> Categories { get; set; } = new();
    public List<MenuItem> Items { get; set; } = new();
    public Dictionary<string, string> CardImages { get; set; } = new();
    public Dictionary<string, long> SoldQuantities { get; set; } = new();
    public string ActiveCategory { get; set; } = "all";
    public string Keyword { get; set; } = "";
    public int Page { get; set; } = 1;
    public int PageCount { get; set; } = 1;
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận.")]
    [Display(Name = "Tên người nhận")]
    public string RecipientName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại không hợp lệ (VD: 0912345678).")]
    [Display(Name = "Số điện thoại")]
    public string RecipientPhone { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ nhận hàng.")]
    [Display(Name = "Địa chỉ nhận hàng")]
    public string Address { get; set; } = "";

    [Display(Name = "Ghi chú cho đơn hàng")]
    public string? Note { get; set; }

    [Display(Name = "Phương thức thanh toán")]
    public string PaymentMethod { get; set; } = "cash";

    [StringLength(64, ErrorMessage = "Tên đăng nhập tối đa 64 ký tự.")]
    public string? PointsUserName { get; set; }
    public int QuotedLoyaltyPercent { get; set; }
    public Guid CheckoutToken { get; set; }

    // Chỉ để hiển thị lại, không nhận từ form
    [BindNever] public List<CartItem> Items { get; set; } = new();
    [BindNever] public int Total { get; set; }
    [BindNever] public int LoyaltyDiscountAmount { get; set; }
    [BindNever] public bool TransferAvailable { get; set; }
    [BindNever] public bool HasQr { get; set; }
}

public record StockRow(string Id, string Name, int? StockQuantity, bool IsSoldOut);
