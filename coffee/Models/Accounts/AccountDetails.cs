namespace CafeDuaHau.Models;

public sealed record MemberOrder(string Id, DateTime Placed, OrderStatus Status, int Amount, bool Assisted, bool Refunded);
public sealed record FavoriteItem(string Name, long Quantity);

public sealed class MemberHistoryQuery
{
    // Keep the account directory filters separate from the member's order history.
    public string? Q { get; set; }
    public string? State { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public OrderStatus? Status { get; set; }
    public int OrderPage { get; set; } = 1;

    public object DirectoryRoute() => new { q = Q, state = State, page = Page, sort = Sort };
    public object HistoryRoute(Guid id, int? orderPage = null) => new
    {
        id, q = Q, state = State, page = Page, sort = Sort,
        from = From?.ToString("yyyy-MM-dd"), to = To?.ToString("yyyy-MM-dd"), status = Status,
        orderPage = orderPage ?? OrderPage
    };
}

public sealed record AccountDetails(AccountRow Account, long Points, bool Online, int Delivered, int Cancelled,
    IReadOnlyList<FavoriteItem> Favorites, string? StaffNote, string NoteRevision, MemberHistoryQuery Filter,
    IReadOnlyList<MemberOrder> Orders, int Matches, int Pages, string? FilterError);
