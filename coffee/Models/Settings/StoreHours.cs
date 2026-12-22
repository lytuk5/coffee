namespace CafeDuaHau.Models;

public sealed record StoreHours(bool Open, string Title, string Detail, int RefreshMs)
{
    public static StoreHours Current(OnlineSettings shop) =>
        At(shop, TimeOnly.FromDateTime(DateTime.UtcNow.AddHours(7)));

    public static StoreHours At(OnlineSettings shop, TimeOnly now)
    {
        const int interval = 30000;
        if (shop.Paused)
            return new(false, "Tạm ngừng nhận đơn", "Vui lòng quay lại sau.", interval);
        if (shop.Opens == shop.Closes)
            return new(true, "Đang nhận đơn", "Phục vụ 24 giờ mỗi ngày", interval);
        var open = shop.IsOpen(now);
        var change = open ? shop.Closes : shop.Opens;
        var day = change > now ? "hôm nay" : "ngày mai";
        var delay = (int)Math.Min(interval, (change - now).TotalMilliseconds + 250);
        return new(open, open ? "Đang nhận đơn" : "Ngoài giờ nhận đơn",
            $"{(open ? "Nhận đến" : "Mở lại lúc")} {change:HH:mm} {day} (giờ Việt Nam)", delay);
    }
}
