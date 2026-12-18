namespace CafeDuaHau.Models;

public class OrderItem
{
    public string ItemId { get; set; } = "";
    public string Name { get; set; } = "";
    public int Price { get; set; }
    public int Quantity { get; set; }
    public bool StockDeducted { get; set; }
    public string? Topping { get; set; }
    public int? Sugar { get; set; }
    public int? Ice { get; set; }
    public string Note { get; set; } = "";
    public string? Size { get; set; }
}
