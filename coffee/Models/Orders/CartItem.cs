namespace CafeDuaHau.Models;

public class CartItem
{
    public string ItemId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Price { get; set; }
    // Refreshed from the menu on every checkout. Never trust a stored or posted list price.
    [System.Text.Json.Serialization.JsonIgnore]
    public int? OriginalPrice { get; set; }
    public string ImageUrl { get; set; } = "";
    public int? Sugar { get; set; }
    public int? Ice { get; set; }
    public string Note { get; set; } = "";
    public string? Size { get; set; }
    public int Quantity { get; set; }

    /// <summary>Hai dòng cùng món + cùng size + cùng ghi chú sẽ được gộp làm một.</summary>
    public string Key => $"{ItemId}::{Size}::{Sugar}::{Ice}::{Note}";

    public long LineTotal => (long)Price * Quantity;
}
