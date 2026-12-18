using System.Security.Claims;
using System.Text.Json;
using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

/// <summary>Giỏ hàng lưu trong Session của người dùng.</summary>
public class CartService(IHttpContextAccessor http)
{
    private string SessionKey
    {
        get
        {
            var user = http.HttpContext!.User;
            if (user.Identity?.IsAuthenticated != true) return "cart:guest";
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("Thiếu mã tài khoản.");
            return user.IsInRole("Admin") ? $"cart:admin:{id}:{user.Identity.Name}" : $"cart:customer:{id}";
        }
    }

    private string VersionKey => SessionKey + ":version";
    private ISession Session => http.HttpContext!.Session;

    public List<CartItem> GetItems()
    {
        var json = Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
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

    public (int Count, long Total) GetSummary()
    {
        var items = GetItems();
        return (items.Sum(i => i.Quantity), items.Sum(i => i.LineTotal));
    }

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
