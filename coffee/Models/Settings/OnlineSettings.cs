using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CafeDuaHau.Models;

public class OnlineSettings : IValidatableObject
{
    public int Id { get; set; } = 1;
    public bool UseMaps { get; set; }
    [MaxLength(400)] public string? ShopAddress { get; set; }
    [Range(0, 1000000)] public int PricePerKm { get; set; }
    [Range(0, 1000)] public double FreeKm { get; set; }
    [MaxLength(48)] public string? ShopPin { get; set; }
    [Range(0, 2000)] public double MaxKm { get; set; }

    public int FeeFor(int meters)
    {
        var chargeable = Math.Max(0m, meters / 1000m - (decimal)FreeKm);
        return checked((int)Math.Round(chargeable * PricePerKm, MidpointRounding.AwayFromZero));
    }

    public bool Paused { get; set; }
    public TimeOnly Opens { get; set; }
    public TimeOnly Closes { get; set; }
    [MaxLength(4000)] public string? Zones { get; set; }
    [MaxLength(4000)] public string? Extras { get; set; }
    [MaxLength(4000)] public string? Coupons { get; set; }
    [ConcurrencyCheck] public Guid Revision { get; set; }

    public bool IsOpen(TimeOnly now) => !Paused && (Opens == Closes ||
        (Opens < Closes ? now >= Opens && now < Closes : now >= Opens || now < Closes));

    [NotMapped] public bool TakingOrders => IsOpen(TimeOnly.FromDateTime(DateTime.UtcNow.AddHours(7)));
    [NotMapped] public Dictionary<string,int> Toppings => Parse(Extras);
    [NotMapped] public Dictionary<string,int> Vouchers => Parse(Coupons, true);

    private static Dictionary<string,int> Parse(string? text, bool voucher = false)
    {
        var values = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var pair = line.Split('=', StringSplitOptions.TrimEntries);
            if (pair.Length != 2 || pair[0].Length is 0 or > 60 || pair[0].Contains("::") ||
                !int.TryParse(pair[1], out int amount) || amount < (voucher ? 1 : 0) ||
                amount > (voucher ? 100 : 1000000) || !values.TryAdd(pair[0], amount))
                throw new FormatException();
        }
        return values;
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(ShopAddress))
            return [new ValidationResult("Nhập địa chỉ quán để tính quãng đường.", [nameof(ShopAddress)])];
        if (!MapPin.Valid(ShopPin))
            return [new ValidationResult("Ghim địa chỉ quán trên bản đồ.", [nameof(ShopPin)])];
        if (!double.IsFinite(MaxKm) || MaxKm > 0 && MaxKm < FreeKm)
            return [new ValidationResult("Phạm vi giao tối đa phải bằng hoặc lớn hơn số km miễn phí.", [nameof(MaxKm)])];
        if (!double.IsFinite(FreeKm))
            return [new ValidationResult("Kiểm tra số km miễn phí.", [nameof(FreeKm)])];
        foreach (var (field, value) in new[] { (nameof(Extras), Extras), (nameof(Coupons), Coupons) })
        {
            try { Parse(value, field == nameof(Coupons)); }
            catch (FormatException) { return [new ValidationResult("Kiểm tra định dạng, tên trùng và mức giá hoặc phần trăm.", [field])]; }
        }
        return [];
    }

    public int? Price(int? price, string? topping)
    {
        if (topping == null) return price;
        return price is int n && Toppings.TryGetValue(topping, out var fee) && n <= int.MaxValue - fee ? n + fee : null;
    }
}
