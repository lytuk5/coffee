namespace CafeDuaHau.Models;

public class SavedAddress
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Address { get; set; } = "";
    public string? DeliveryPin { get; set; }
    public string? Zone { get; set; }
    public bool IsDefault { get; set; }
}
