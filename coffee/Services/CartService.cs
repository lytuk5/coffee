using System.Security.Claims;
using System.Text.Json;
using CafeDuaHau.Models;
using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

/// <summary>Giỏ thành viên theo tài khoản, giỏ khách và quản trị viên theo phiên.</summary>
public partial class CartService(IHttpContextAccessor http, CafeDbContext database)
{
    private Guid? CustomerId => http.HttpContext!.User.IsInRole("Customer")
        ? CustomerIdentity.GetId(http.HttpContext.User) : null;

    internal const int MaxLines = 50;
    internal const string GuestCartKey = "cart:guest:v2";

    private string SessionKey
    {
        get
        {
            var user = http.HttpContext!.User;
            if (user.Identity?.IsAuthenticated != true) return GuestCartKey;
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("Thiếu mã tài khoản.");
            return user.IsInRole("Admin") ? $"cart:admin:{id}:{user.Identity.Name}" : $"cart:customer:{id}";
        }
    }

    private string VersionKey => SessionKey + ":version";
    private ISession Session => http.HttpContext!.Session;

    // Keep a missing row as part of the snapshot too. A second Find could
    // otherwise overwrite a cart just created by another request.
    private bool readEmptyCart;

    public List<CartItem> GetItems()
    {
        var json = CustomerId is Guid id
            ? database.CustomerCarts.Find(id)?.ItemsJson
            : Session.GetString(SessionKey);
        readEmptyCart = json == null && CustomerId.HasValue;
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
        if (CustomerId is Guid id)
        {
            var row = readEmptyCart ? null : database.CustomerCarts.Find(id);
            if (row == null)
            {
                if (items.Count == 0) return;
                database.CustomerCarts.Add(new CustomerCart { CustomerId = id, ItemsJson = json });
            }
            else
            {
                if (row.ItemsJson == json) return;
                row.ItemsJson = json;
                row.Revision = Guid.NewGuid();
            }
            try { database.SaveChanges(); readEmptyCart = false; }
            catch (DbUpdateException ex) when (ex.Entries.Count == 1 &&
                ex.Entries[0].Entity is CustomerCart &&
                (ex is DbUpdateConcurrencyException ||
                 ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 }))
            {
                throw new CartConflictException();
            }
            return;
        }

        if (Session.GetString(SessionKey) == json)
            return;

        Session.SetString(SessionKey, json);
        Session.SetString(VersionKey, Guid.NewGuid().ToString("N"));
    }

    public Guid GetVersion()
    {
        if (CustomerId is Guid id) return database.CustomerCarts.Find(id)?.Revision ?? Guid.Empty;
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
        if (items.Count == 0) return (0, 0);
        var ids = items.Select(i => i.ItemId).Distinct().ToList();
        var menu = database.MenuItems.AsNoTracking().Where(m => ids.Contains(m.Id)).ToDictionary(m => m.Id);
        long total = items.Sum(i => (long)(menu.GetValueOrDefault(i.ItemId)?.GetUnitPrice(i.Size) ?? i.Price) * i.Quantity);
        return (items.Sum(i => i.Quantity), total);
    }

    public bool TryAdd(CartItem newItem, int? stockQuantity)
    {
        var items = GetItems();
        if (!TryAppend(items, newItem, stockQuantity)) return false;
        Save(items);
        return true;
    }

    private static bool TryAppend(List<CartItem> items, CartItem newItem, int? stockQuantity)
    {
        var existing = items.FirstOrDefault(i => i.Key == newItem.Key);
        if ((existing == null && items.Count >= MaxLines) ||
            (existing?.Quantity ?? 0) + newItem.Quantity > 99 ||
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
        return true;
    }

    public void Remove(string key)
    {
        var items = GetItems();
        items.RemoveAll(i => i.Key == key);
        Save(items);
    }

    public void ClearSessionCart()
    {
        Session.Remove(SessionKey);
        Session.Remove(VersionKey);
    }
}
