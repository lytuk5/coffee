using System.Text;
using System.Text.RegularExpressions;

namespace CafeDuaHau.Services;

public sealed class AddressLookup(GrabMaps grab, Geoapify geo)
{
    internal static string Key(string value)
    {
        var text = value.ToLowerInvariant().Replace('đ', 'd').Replace('ð', 'd').Normalize(NormalizationForm.FormD);
        text = Regex.Replace(text, @"\p{Mn}", "");
        text = Regex.Replace(text, @"[^a-z0-9/]+", " ");
        text = Regex.Replace(text, @"\b(tp hcm|tphcm|tp ho chi minh|thanh pho ho chi minh|ho chi minh city|hcmc)\b", "ho chi minh");
        text = Regex.Replace(text, @"\b(?:ql|quoc lo) *(\d+) *([a-z]?)\b", "quoc lo $1$2");
        text = Regex.Replace(text, @"\b(?:phuong|p) +(?=[a-z])", "");
        text = Regex.Replace(text, @"\bq *(\d+)\b", "quan $1");
        text = Regex.Replace(text, @"^so (?=\d)|(?<=\d )duong\b", " ");
        return Regex.Replace(text, @" +", " ").Trim();
    }

    public async Task<(string? Pin, string? Label, string? Error)> Find(string? address, CancellationToken cancellation,
        string? shopPin = null, double maxKm = 0, List<DeliveryChoice>? choices = null)
    {
        if (string.IsNullOrWhiteSpace(address) || address.Trim().Length is < 6 or > 400)
            return (null, null, "Nhập số nhà, tên đường hoặc tên địa điểm.");
        return grab.Enabled ? await grab.Find(address.Trim(), cancellation)
            : await geo.Find(address.Trim(), cancellation, shopPin, maxKm, choices);
    }
}
