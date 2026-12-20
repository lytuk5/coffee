using System.Text.Json;
using System.Text.RegularExpressions;
using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

public sealed class Geoapify(IConfiguration config, IHttpClientFactory clients, ILogger<Geoapify> logger)
{
    public bool Enabled => !string.Equals(config["Delivery:Provider"], "GrabMaps", StringComparison.OrdinalIgnoreCase);
    private long retryAfter;

    private async Task<JsonElement> Request(string path, CancellationToken ct)
    {
        var key = config["Geoapify:ApiKey"];
        if (string.IsNullOrWhiteSpace(key)) throw new InvalidOperationException("Missing Geoapify configuration.");
        if (Environment.TickCount64 < Interlocked.Read(ref retryAfter))
            throw new HttpRequestException("Rate limited", null, System.Net.HttpStatusCode.TooManyRequests);
        using var client = clients.CreateClient(nameof(Geoapify));
        var endpoint = "https://api.geoapify.com/v1/";
        if (key == "local-fixture" && config.GetConnectionString("CafeDatabase")?.Contains("Database=CafeDuaHauTest_") == true)
            endpoint = config["MockOffline"] == "true" && path.StartsWith("routing?")
                ? "http://127.0.0.1:5898/offline/" : "http://127.0.0.1:5898/v1/";
        using var response = await client.GetAsync(endpoint + path +
            "&apiKey=" + Uri.EscapeDataString(key), ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Geoapify returned HTTP {Status}", (int)response.StatusCode);
            if ((int)response.StatusCode == 429)
            {
                var delay = response.Headers.RetryAfter?.Delta?.TotalMilliseconds ?? 60000;
                Interlocked.Exchange(ref retryAfter, Environment.TickCount64 + (long)Math.Clamp(delay, 1000, 86400000));
            }
            response.EnsureSuccessStatusCode();
        }
        return await response.Content.ReadFromJsonAsync<JsonElement>(ct);
    }

    private static string Field(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) ? value.GetString() ?? "" : "";

    private static string Normalize(string text)
    {
        // Strip the road prefix before folding accents, preserving names such as Dương Bá Trạc.
        var value = Regex.Replace(text.ToLowerInvariant().Normalize(), @"\bđường\s+", " ")
            .Replace('đ', 'd').Replace('ð', 'd').Normalize(System.Text.NormalizationForm.FormD);
        value = Regex.Replace(value, @"\p{Mn}", "");
        value = Regex.Replace(value, @"[^a-z0-9/]+", " ").Trim();
        value = Regex.Replace(value, @"\b(tp hcm|tphcm|tp ho chi minh|thanh pho ho chi minh|hcmc|hcm)\b", "ho chi minh");
        value = Regex.Replace(value, @"\bq *(\d+)\b", "quan $1");
        value = Regex.Replace(value, @"\bp +", "phuong ");
        return Regex.Replace(value, @"^so (?=\d)", "");
    }

    private static bool AreaMatches(JsonElement item, string area)
    {
        if (area.Length == 0) return true;
        var parts = new[] { "neighbourhood", "quarter", "suburb", "district", "city", "county", "state", "country" }
            .Select(field => Normalize(Field(item, field))).Where(part => part.Length > 0).Distinct();
        var remaining = area;
        foreach (var part in parts)
        {
            if (remaining == part) return true;
            if (remaining.StartsWith(part + " ", StringComparison.Ordinal))
                remaining = remaining[(part.Length + 1)..];
        }
        return false;
    }

    private static bool Matches(JsonElement item, string address)
    {
        var type = Field(item, "result_type");
        if (Field(item, "country_code") != "vn" || type is not ("building" or "amenity")) return false;
        var input = Normalize(address);
        var number = Regex.Match(input, @"^\d[\w/]*").Value;
        string expected;
        if (number.Length > 0)
        {
            var street = Normalize(Field(item, "street"));
            if (street.Length == 0 || number != Normalize(Field(item, "housenumber"))) return false;
            if (number.Contains('/') && (!item.TryGetProperty("rank", out var rank) ||
                !rank.TryGetProperty("confidence", out var confidence) || confidence.GetDouble() < 0.7))
                return false;
            expected = number + " " + street;
        }
        else
        {
            expected = Normalize(Field(item, "name"));
            if (expected.Length < 4) return false;
        }
        if (input != expected && !input.StartsWith(expected + " ", StringComparison.Ordinal)) return false;
        var area = input[expected.Length..].Trim();
        return AreaMatches(item, area);
    }

    public async Task<(string? Pin, string? Label, string? Error)> Find(string address, CancellationToken ct)
    {
        try
        {
            var query = Regex.Replace(address, @"(?i),\s*(thành phố |tp\.?\s*)?hồ chí minh\s*$", ", TP.HCM");
            var data = await Request("geocode/search?format=json&lang=vi&filter=countrycode:vn&limit=5&text=" +
                Uri.EscapeDataString(query), ct);
            var matches = new Dictionary<string, string>();
            foreach (var item in data.GetProperty("results").EnumerateArray())
            {
                if (!Matches(item, address)) continue;
                var label = Field(item, "formatted");
                var pin = FormattableString.Invariant($"{item.GetProperty("lon").GetDouble():0.000000#},{item.GetProperty("lat").GetDouble():0.000000#}");
                if (MapPin.Valid(pin) && !string.IsNullOrWhiteSpace(label)) matches[pin] = label;
            }
            if (matches.Count == 0 && address.Contains('/'))
                return (null, null, "Chưa xác minh được số nhà trong hẻm. Nhập đủ số nhà, tên đường, phường và thành phố.");
            if (matches.Count == 0 && Normalize(address).StartsWith("chung cu "))
                return (null, null, "Chưa xác định được chung cư. Nhập tên tòa nhà và phường. Ghi tầng, số căn vào ghi chú.");
            if (matches.Count == 0)
                return (null, null, "Chưa xác định được điểm giao. Kiểm tra số nhà, tên đường hoặc nhập tên địa điểm kèm phường, thành phố.");
            if (matches.Count > 1)
                return (null, null, "Có nhiều điểm trùng tên. Hãy thêm phường hoặc quận và thành phố.");
            var match = matches.Single();
            return (match.Key, match.Value, null);
        }
        catch (HttpRequestException e) when ((int?)e.StatusCode == 429)
        {
            return (null, null, "Đã đạt giới hạn tra địa chỉ. Vui lòng thử lại sau.");
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException
            or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            return (null, null, "Dịch vụ tra địa chỉ tạm thời chưa sẵn sàng. Vui lòng thử lại sau.");
        }
    }

    public async Task<double> Distance(string shop, string pin, CancellationToken ct)
    {
        static string Waypoint(string value)
        {
            var parts = value.Split(',');
            return $"{parts[1]},{parts[0]}";
        }
        var data = await Request($"routing?waypoints={Waypoint(shop)}%7C{Waypoint(pin)}&mode=drive&units=metric&format=geojson", ct);
        var features = data.GetProperty("features");
        if (features.GetArrayLength() != 1) throw new InvalidOperationException("Missing route.");
        var route = features[0].GetProperty("properties");
        var meters = route.GetProperty("distance").GetDouble();
        if (Field(route, "distance_units") != "meters" || !double.IsFinite(meters) || meters > int.MaxValue ||
            meters < 0 || (meters < 0.5 && !shop.Split(',').Select(x => decimal.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).SequenceEqual(pin.Split(',').Select(x => decimal.Parse(x, System.Globalization.CultureInfo.InvariantCulture)))))
            throw new InvalidOperationException("Invalid route distance.");
        return meters;
    }
}
