using System.Security.Cryptography;
using System.Text.Json;
using CafeDuaHau.Models;
using Microsoft.AspNetCore.DataProtection;

namespace CafeDuaHau.Services;

public sealed class DeliveryRoutes(IDataProtectionProvider provider, GrabMaps grab, Geoapify geo)
{
    private readonly ITimeLimitedDataProtector quotes =
        provider.CreateProtector("CafeDuaHau.Delivery.Quote.v3", geo.Enabled ? "Geoapify:drive" : grab.QuoteScope).ToTimeLimitedDataProtector();
    private record Quote(Guid Revision, Guid Cart, string Address, string Pin, int Meters);

    public (int Meters, int RemainingMs)? Read(OnlineSettings settings, Guid cart, string? address, string? pin, string? token)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 5000) return null;
        try
        {
            var q = JsonSerializer.Deserialize<Quote>(quotes.Unprotect(token, out var expires));
            return q != null && q.Revision == settings.Revision && q.Cart == cart &&
                q.Address == address?.Trim() && q.Pin == pin ? (q.Meters, Math.Max(0, (int)(expires - DateTimeOffset.UtcNow).TotalMilliseconds)) : null;
        }
        catch (Exception e) when (e is CryptographicException or FormatException or JsonException) { return null; }
    }

    public async Task<(string? Token, string? Error)> Calculate(OnlineSettings settings, Guid cart,
        string? address, string? pin, CancellationToken cancellation)
    {
        if (!MapPin.Valid(settings.ShopPin)) return (null, "Quán cần ghim lại vị trí trước khi nhận đơn.");
        if (!MapPin.Valid(pin)) return (null, "Chọn điểm giao trên bản đồ Việt Nam.");
        if (string.IsNullOrWhiteSpace(address) || address.Trim().Length is < 6 or > 400)
            return (null, "Nhập số nhà, tên đường, phường/xã và tỉnh/thành phố.");
        try
        {
            var length = grab.Enabled
                ? await grab.Distance(settings.ShopPin!, pin!, cancellation)
                : await geo.Distance(settings.ShopPin!, pin!, cancellation);
            if (settings.MaxKm > 0 && length > settings.MaxKm * 1000)
                return (null, $"Điểm nhận cách quán {length / 1000:0.##} km, vượt giới hạn giao {settings.MaxKm} km.");
            var meters = (int)Math.Round(length, MidpointRounding.AwayFromZero);
            try { _ = settings.FeeFor(meters); }
            catch (OverflowException)
            {
                return (null, "Địa chỉ vượt quá phạm vi tính phí. Vui lòng liên hệ quán.");
            }
            var quote = new Quote(settings.Revision, cart, address.Trim(), pin!, meters);
            return (quotes.Protect(JsonSerializer.Serialize(quote), TimeSpan.FromMinutes(10)), null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException
            or CryptographicException or FormatException or InvalidOperationException or KeyNotFoundException)
        {
            return (null, "Dịch vụ tính đường tạm thời chưa sẵn sàng. Vui lòng thử lại hoặc liên hệ quán.");
        }
    }
}
