using System.Text.Json;
using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

/// <summary>Giỏ hàng lưu trong Session của người dùng.</summary>
public class CartService
{
    private const string SessionKey = "cart";
    private const string VersionKey = "cart-version";
    private readonly IHttpContextAccessor _http;

    public CartService(IHttpContextAccessor http) => _http = http;

    private ISession Session => _http.HttpContext!.Session;

    public List<CartItem> GetItems()
    {
        var json = Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json)) return new List<CartItem>();
        try
        {
            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }
        catch (JsonException)
        {
            return new List<CartItem>();
        }
    }

    public void Save(List<CartItem> items)
    {
        var json = JsonSerializer.Serialize(items);
        if (Session.GetString(SessionKey) == json)
            return;

        Session.SetString(SessionKey, json);
        Session.SetString(VersionKey, Guid.NewGuid().ToString("N"));
    }

    public Guid GetVersion()
    {
        if (Guid.TryParseExact(Session.GetString(VersionKey), "N", out var version))
            return version;

        version = Guid.NewGuid();
        Session.SetString(VersionKey, version.ToString("N"));
        return version;
    }

    public int Count => GetItems().Sum(i => i.Quantity);
    public long Total => GetItems().Sum(i => i.LineTotal);

    public bool TryAdd(CartItem newItem, int? stockQuantity)
    {
        var items = GetItems();
        var existing = items.FirstOrDefault(i => i.Key == newItem.Key);
        if ((existing?.Quantity ?? 0) + newItem.Quantity > 99 ||
            (stockQuantity is int stock &&
                items.Where(i => i.ItemId == newItem.ItemId).Sum(i => i.Quantity) + newItem.Quantity > stock))
            return false;

        if (existing != null)
        {
            existing.Name = newItem.Name;
            existing.Price = newItem.Price;
            existing.ImageUrl = newItem.ImageUrl;
            existing.Quantity += newItem.Quantity;
        }
        else items.Add(newItem);
        Save(items);
        return true;
    }

    public void ChangeQuantity(string key, int delta)
    {
        var items = GetItems();
        var target = items.FirstOrDefault(i => i.Key == key);
        if (target == null) return;

        target.Quantity = Math.Min(99, target.Quantity + delta);
        if (target.Quantity <= 0) items.Remove(target);
        Save(items);
    }

    public void Remove(string key)
    {
        var items = GetItems();
        items.RemoveAll(i => i.Key == key);
        Save(items);
    }

    public void Clear()
    {
        Session.Remove(SessionKey);
        Session.Remove(VersionKey);
    }
}
