using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CafeDuaHau.Models;

public sealed class PaymentSettingsForm
{
    [Required(ErrorMessage = "Nhập tên ngân hàng.")]
    [StringLength(80)]
    [Display(Name = "Tên ngân hàng")]
    public string BankName { get; set; } = "";

    [Required(ErrorMessage = "Nhập mã ngân hàng theo danh sách SePay.")]
    [RegularExpression("[A-Za-z0-9]{2,20}", ErrorMessage = "Mã ngân hàng chỉ gồm chữ và số.")]
    [Display(Name = "Mã ngân hàng dùng cho QR")]
    public string BankCode { get; set; } = "";

    [Required(ErrorMessage = "Nhập số tài khoản.")]
    [RegularExpression("[0-9]{3,19}", ErrorMessage = "Số tài khoản phải gồm từ 3 đến 19 chữ số.")]
    [Display(Name = "Số tài khoản")]
    public string AccountNumber { get; set; } = "";

    [Required(ErrorMessage = "Nhập tên chủ tài khoản.")]
    [StringLength(80)]
    [Display(Name = "Tên chủ tài khoản")]
    public string AccountName { get; set; } = "";

    [Display(Name = "Ảnh tham chiếu tài khoản hoặc QR ngân hàng")]
    public IFormFile? ReferenceImage { get; set; }

    [BindNever] public bool HasImage { get; set; }
}
