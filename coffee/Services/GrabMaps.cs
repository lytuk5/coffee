using System.Text.Json;
using System.Text.RegularExpressions;
using CafeDuaHau.Models;

namespace CafeDuaHau.Services;

public sealed class GrabMaps(IConfiguration config, IHttpClientFactory clients, ILogger<GrabMaps> logger)
{
    public bool Enabled => config["Delivery:Provider"]?.Equals("GrabMaps", StringComparison.OrdinalIgnoreCase) == true;
    public string QuoteScope => Enabled
        ? $"GrabMaps:{config["GrabMaps:PlaceIndex"]}:{config["GrabMaps:RouteCalculator"]}:Car"
        : "Geoapify:drive";

    private async Task<JsonElement> Post(string service, string resource, string operation,
        object payload, CancellationToken cancellation)
    {
        var key = config["GrabMaps:ApiKey"];
        var name = config[$"GrabMaps:{resource}"];
        if (string.IsNullOrWhiteSpace(key) || name == null || !Regex.IsMatch(name, @"^[a-zA-Z0-9_.-]{1,100}\z"))
            throw new InvalidOperationException("Missing GrabMaps configuration.");

        var kind = service == "places" ? "indexes" : "calculators";
        var url = $"https://{service}.geo.ap-southeast-1.amazonaws.com/{service}/v0/{kind}/{name}/{operation}?key={Uri.EscapeDataString(key)}";
        using var client = clients.CreateClient(nameof(GrabMaps));
        using var response = await client.PostAsJsonAsync(url, payload,
            JsonSerializerOptions.Default, cancellation);
        if (!response.IsSuccessStatusCode)
        {
            // Never log the URL, API key, request, or response body.
            logger.LogWarning("GrabMaps {Service} returned HTTP {Status}", service, (int)response.StatusCode);
            response.EnsureSuccessStatusCode();
        }
        var root = await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);
        if (root.GetProperty("Summary").GetProperty("DataSource").GetString() != "Grab")
            throw new InvalidOperationException("Unexpected data provider.");
        return root;
    }

    public async Task<(string? Pin, string? Label, string? Error)> Find(string address, CancellationToken cancellation)
    {
        const string clarify = "Chưa xác định được điểm giao. Hãy thêm số nhà, tên đường, phường và tỉnh/thành phố.";
        try
        {
            var data = await Post("places", "PlaceIndex", "search/text",
                new { Text = address, FilterCountries = new[] { "VNM" }, MaxResults = 5 }, cancellation);
            var input = AddressLookup.Key(address);
            var matches = new Dictionary<string, string>();
            foreach (var result in data.GetProperty("Results").EnumerateArray())
            {
                var place = result.GetProperty("Place");
                var label = place.GetProperty("Label").GetString();
                if (string.IsNullOrWhiteSpace(label) || place.GetProperty("Country").GetString() != "VNM"
                    || (place.TryGetProperty("Interpolated", out var estimated) && estimated.GetBoolean())) continue;
                var key = AddressLookup.Key(label);
                if (input.Length < 4 || !key.StartsWith(input + " ", StringComparison.Ordinal) && key != input)
                    continue;
                var number = Regex.Match(input, @"^\d[\w/]*").Value;
                if (number.Length > 0)
                {
                    if (!place.TryGetProperty("AddressNumber", out var house) ||
                        AddressLookup.Key(house.GetString() ?? "") != number ||
                        !place.TryGetProperty("Street", out var street)) continue;
                    var road = Regex.Replace(AddressLookup.Key(street.GetString() ?? ""), "^duong ", "");
                    if (road.Length == 0 || !(" " + input + " ").Contains(" " + road + " ")) continue;
                }
                else if (!place.TryGetProperty("Categories", out var categories) ||
                         !categories.EnumerateArray().Any(c => c.GetString() == "PointOfInterest")) continue;
                var point = place.GetProperty("Geometry").GetProperty("Point");
                var pin = FormattableString.Invariant($"{point[0].GetDouble():F7},{point[1].GetDouble():F7}");
                if (MapPin.Valid(pin)) matches[pin] = label;
            }
            if (matches.Count == 0) return (null, null, clarify);
            if (matches.Count > 1) return (null, null, "Có nhiều điểm trùng tên. Hãy thêm phường hoặc quận và thành phố.");
            var match = matches.Single();
            return (match.Key, match.Value + " · © Grab", null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException
            or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException or FormatException)
        {
            return (null, null, "Dịch vụ tra địa chỉ tạm thời chưa sẵn sàng. Vui lòng thử lại sau.");
        }
    }

    public async Task<double> Distance(string shop, string pin, CancellationToken cancellation)
    {
        static double[] Coordinates(string value) =>
            value.Split(',').Select(s => double.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var data = await Post("routes", "RouteCalculator", "calculate/route", new
        {
            DeparturePosition = Coordinates(shop), DestinationPosition = Coordinates(pin),
            TravelMode = "Car", DistanceUnit = "Kilometers"
        }, cancellation);
        var summary = data.GetProperty("Summary");
        var meters = summary.GetProperty("Distance").GetDouble() * 1000;
        if (summary.GetProperty("DistanceUnit").GetString() != "Kilometers" ||
            !double.IsFinite(meters) || meters < 0 || meters > int.MaxValue ||
            (meters < 0.5 && !Coordinates(shop).SequenceEqual(Coordinates(pin))))
            throw new InvalidOperationException("Invalid route distance.");
        return meters;
    }
}
