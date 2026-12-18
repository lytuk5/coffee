using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public class MenuReview
{
    public string MenuItemId { get; set; } = "";
    public Guid CustomerAccountId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
