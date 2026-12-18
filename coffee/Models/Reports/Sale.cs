namespace CafeDuaHau.Models;

public record Sale(string Id, DateTime At, string Method, long Amount, long DeliveryFee, List<OrderItem> Lines)
{
    public long Units => Lines.Sum(l => (long)l.Quantity);
    public string Items => string.Join(", ", Lines.Select(l => $"{l.Quantity} × {l.Name}"));
}
