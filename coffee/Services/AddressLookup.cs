using System.Text;
using System.Text.RegularExpressions;

namespace CafeDuaHau.Services;

public sealed class AddressLookup(IConfiguration configuration, ILogger<AddressLookup> logger)
{
    private record Place(string Pin, string Label);
    private readonly object gate = new();
    private Dictionary<string, List<Place>>? index;
    private readonly string path = configuration["Osrm:AddressIndex"] ?? Path.Combine(
        !OperatingSystem.IsWindows() ? Path.Combine(AppContext.BaseDirectory, "App_Data", "OSRM") : Directory.Exists(@"D:\") ? @"D:\OSRM" : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OSRM"),
        "hcm", "addresses.tsv");

    private static string Key(string value)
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

    private Dictionary<string, List<Place>> Load()
    {
        var data = new Dictionary<string, List<Place>>();
        foreach (var line in File.ReadLines(path))
        {
            var c = line.Split('\t');
            if (c.Length != 5 || !Models.MapPin.Valid(c[0])) continue;
            var street = $"{c[2]} {c[3]}".Trim();
            var area = Regex.Replace(c[4], @"^(1[0-2]|[1-9])(?=, (Hồ Chí Minh|Ho Chi Minh))", "Quận $1");
            var label = string.Join(", ", new[] { c[1], street, area }.Where(x => x.Length > 0));
            var shortLabel = area.Length > 0 ? $"{street}, {area}" : street;
            foreach (var part in new[] { c[1], c[2] != "" && c[3] != "" ? street : "", label })
            {
                if (part.Length < 4) continue;
                var place = new Place(c[0], part == street ? shortLabel : label);
                var key = Key(part);
                if (!data.TryGetValue(key, out var entries)) data[key] = entries = [];
                if (!entries.Contains(place)) entries.Add(place);
            }
        }
        // Some public landmarks have a name but no street number in OpenStreetMap.
        foreach (var alias in configuration.GetSection("Osrm:AddressAliases").GetChildren())
        {
            var name = alias["Place"];
            var address = alias["Address"];
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(address) ||
                !data.TryGetValue(Key(name), out var places) || places.Count != 1) continue;
            var place = new Place(places[0].Pin, $"{name}, {alias["Area"]}");
            var key = Key(address);
            if (!data.TryGetValue(key, out var entries)) data[key] = entries = [];
            entries.Add(place);
            if (alias["Area"] is string area) data.TryAdd(Key(address + " " + area), [place]);
        }
        return data;
    }

    public (string? Pin, string? Label, string? Error) Find(string? address)
    {
        if (string.IsNullOrWhiteSpace(address) || address.Trim().Length is < 6 or > 400)
            return (null, null, "Nhập số nhà, tên đường hoặc tên địa điểm.");
        try
        {
            lock (gate) index ??= Load();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(e, "Cannot read delivery address index {Path}", path);
            return (null, null, "Tạm thời không thể tra địa chỉ. Vui lòng thử lại sau.");
        }
        var key = Key(address);
        if (!index.TryGetValue(key, out var matches))
        {
            var parts = address.Split(',', 2, StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && index.TryGetValue(Key(parts[0]), out var group))
            {
                var areas = parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                matches = group.Where(p => areas.All(a => (" " + Key(p.Label) + " ").Contains(" " + Key(a) + " "))).ToList();
            }
        }
        if (matches == null || matches.Count == 0)
            return (null, null, "Chưa tìm thấy địa chỉ. Thử thêm quận hoặc nhập tên địa điểm nhận hàng.");
        if (matches.Select(p => p.Pin).Distinct().Count() > 1)
            return (null, null, "Có nhiều địa điểm trùng tên. Thêm quận sau dấu phẩy để xác định điểm giao.");
        return (matches[0].Pin, matches[0].Label, null);
    }
}
