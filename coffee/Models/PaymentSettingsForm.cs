using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public sealed class PaymentSettingsForm
{
    public IFormFile? ReferenceImage { get; set; }

    [Required(ErrorMessage = "Chọn ngân hàng.")]
    [StringLength(80)]
    [Display(Name = "Tên ngân hàng")]
    public string BankName { get; set; } = "";

    [Required(ErrorMessage = "Nhập số tài khoản.")]
    [RegularExpression("[0-9]{3,19}", ErrorMessage = "Số tài khoản phải gồm từ 3 đến 19 chữ số.")]
    [Display(Name = "Số tài khoản")]
    public string AccountNumber { get; set; } = "";

    [Required(ErrorMessage = "Nhập tên chủ tài khoản.")]
    [StringLength(80)]
    [Display(Name = "Tên chủ tài khoản")]
    public string AccountName { get; set; } = "";
}
