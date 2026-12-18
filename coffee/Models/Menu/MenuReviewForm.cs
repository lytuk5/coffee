using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public class MenuReviewForm
{
    [Range(1, 5, ErrorMessage = "Vui lòng chọn từ 1 đến 5 sao.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập nhận xét.")]
    [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1.000 ký tự.")]
    public string Comment { get; set; } = "";
}
