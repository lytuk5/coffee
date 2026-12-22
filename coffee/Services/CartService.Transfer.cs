using System.Security.Claims;
using System.Text.Json;
using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public sealed record GuestLine(CartItem Item, int? UnitPrice, string? Problem, int Existing, int? Stock)
{
    public string Choice(int index) => $"{index}:{UnitPrice}";
}

public sealed record GuestCartOffer(Guid Revision, Guid AccountRevision, List<GuestLine> Lines);

public partial class CartService
{
    private const string OfferKey = "cart:guest:offer";
    private const string GuestVersion = GuestCartKey + ":version";

    public void OfferGuestCart(string login)
    {
        if (Session.GetString(GuestCartKey) != null && Session.GetString(GuestVersion) is string revision)
            Session.SetString(OfferKey, $"{login}:{revision}");
    }

    public void DismissGuestCart() => Session.Remove(OfferKey);

    public GuestCartOffer? GuestOffer()
    {
        if (CustomerId == null || Session.GetString(OfferKey) is not string binding ||
            !Guid.TryParseExact(Session.GetString(GuestVersion), "N", out var revision) ||
            http.HttpContext!.User.FindFirstValue("session_id") is not string login ||
            binding != $"{login}:{revision:N}" ||
            Session.GetString(GuestCartKey) is not string json) return null;
        List<CartItem>? guest;
        try { guest = JsonSerializer.Deserialize<List<CartItem>>(json); }
        catch (JsonException) { return null; }
        if (guest is not { Count: > 0 and <= MaxLines }) return null;

        var ids = guest.Select(i => i.ItemId).Distinct().ToList();
        var menu = database.MenuItems.AsNoTracking().Where(i => ids.Contains(i.Id)).ToDictionary(i => i.Id);
        var before = GetVersion();
        var account = GetItems();
        if (before != GetVersion()) return null;
        List<GuestLine> lines = [];
        foreach (var item in guest)
        {
            var dish = menu.GetValueOrDefault(item.ItemId);
            var price = dish?.GetUnitPrice(item.Size);
            var existing = account.Find(i => i.Key == item.Key)?.Quantity ?? 0;
            string? problem = dish == null || !dish.IsAvailable ? "Món đã hết hoặc ngừng bán"
                : price == null || (!dish.HasDrinkOptions && (item.Sugar != null || item.Ice != null)) ? "Tùy chọn đã thay đổi"
                : existing == 0 && account.Count >= MaxLines ? "Giỏ đã đủ 50 dòng"
                : existing + item.Quantity > 99 ? "Vượt 99 phần mỗi dòng"
                : dish.StockQuantity is int stock && account.Where(i => i.ItemId == item.ItemId).Sum(i => i.Quantity) + item.Quantity > stock ? "Không đủ hàng"
                : null;
            if (dish != null)
            {
                item.Name = dish.Name;
                item.ImageUrl = dish.ImageUrl;
            }
            lines.Add(new(item, price, problem, existing, dish?.StockQuantity));
        }
        return new(revision, GetVersion(), lines);
    }

    public bool TransferGuestCart(GuestCartOffer offer, string[] choices)
    {
        var selected = choices.ToHashSet(StringComparer.Ordinal);
        if (selected.Count == 0 || selected.Count != choices.Length || GetVersion() != offer.AccountRevision) return false;
        var items = GetItems();
        if (!readEmptyCart && offer.AccountRevision == Guid.Empty) return false;
        List<CartItem> remaining = [];
        for (int index = 0; index < offer.Lines.Count; index++)
        {
            var line = offer.Lines[index];
            var item = line.Item;
            if (!selected.Remove(line.Choice(index)))
            {
                remaining.Add(item);
                continue;
            }
            if (line.Problem != null || line.UnitPrice is not int price) return false;
            item.Price = price;
            if (!TryAppend(items, item, line.Stock)) return false;
        }
        if (selected.Count != 0) return false;

        // Persist all selected lines together. Revision conflicts leave the guest cart intact.
        Save(items);
        DismissGuestCart();
        if (remaining.Count == 0)
        {
            Session.Remove(GuestCartKey);
            Session.Remove(GuestVersion);
        }
        else
        {
            Session.SetString(GuestCartKey, JsonSerializer.Serialize(remaining));
            Session.SetString(GuestVersion, Guid.NewGuid().ToString("N"));
        }
        return true;
    }
}
