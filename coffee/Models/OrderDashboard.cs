namespace CafeDuaHau.Models;

public sealed record OrderCounts(int All, int Pending, int Waiting, int Delivered);

public sealed record OrderDashboard(List<Order> Rows, int Page, int Pages, int Matches,
    OrderCounts Counts, string? Query, OrderStatus? Stage, string? Payment)
{
    public const int PageSize = 10;
    public Dictionary<Guid, string> Recipients { get; set; } = [];
    public Dictionary<string, string> Images { get; set; } = [];
}
