using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

if (args is ["--geoapify-live"])
{
    var live = new ConfigurationManager();
    live.AddUserSecrets(typeof(Geoapify).Assembly);
    live.AddEnvironmentVariables();
    if (string.IsNullOrWhiteSpace(live["Geoapify:ApiKey"]))
    {
        Console.Error.WriteLine("Missing Geoapify:ApiKey in web project user secrets or environment.");
        return 2;
    }
    live["Delivery:Provider"] = "Geoapify";
    using var factory = new PublicApi();
    var service = new Geoapify(live, factory, NullLogger<Geoapify>.Instance);
    var destination = await service.Find("Bưu điện Trung tâm Sài Gòn", CancellationToken.None);
    if (destination.Pin == null || destination.Label == null ||
        !destination.Label.Contains("Hồ Chí Minh", StringComparison.OrdinalIgnoreCase))
    {
        Console.Error.WriteLine(destination.Error ?? "Check the returned city.");
        return 3;
    }
    Console.WriteLine(destination.Label);
    try
    {
        var distance = await service.Distance("106.705600,10.787800", destination.Pin, CancellationToken.None);
        Console.WriteLine($"Public test route: {distance} m");
        return distance is > 0 and < 10000 ? 0 : 4;
    }
    catch (Exception error)
    {
        Console.Error.WriteLine($"Route failed: {error.GetType().Name}");
        return 5;
    }
}

var config = new ConfigurationManager
{
    ["Delivery:Provider"] = "GrabMaps",
    ["GrabMaps:PlaceIndex"] = "test",
    ["GrabMaps:RouteCalculator"] = "test",
    ["GrabMaps:ApiKey"] = "fixture"
};
using var mock = new Mock();
var maps = new GrabMaps(config, mock, NullLogger<GrabMaps>.Instance);
var geo = new Geoapify(config, mock, NullLogger<Geoapify>.Instance);
var lookup = new AddressLookup(maps, geo);
var protection = new EphemeralDataProtectionProvider();
var routes = new DeliveryRoutes(protection, maps, geo);
var settings = new OnlineSettings { ShopPin = "106.7,10.8", PricePerKm = 5000, MaxKm = 5 };
var cart = Guid.NewGuid();
const string address = "12/3 Nguyễn Huệ";
var ct = CancellationToken.None;
static void Check(bool condition, string test)
{
    if (!condition) throw new Exception(test);
    Console.WriteLine("PASS " + test);
}
var match = await lookup.Find(address, ct);
Check(match.Pin == "106.7100000,10.8100000", "Vietnamese alley address");
Check((await lookup.Find("Nguyễn Huệ", ct)).Pin == null, "street without a number");
var quote = await routes.Calculate(settings, cart, address, match.Pin, ct);
Check(routes.Read(settings, cart, address, match.Pin, quote.Token)?.Meters == 3400, "Grab km to meters");
Check(routes.Read(settings, cart, address + " A", match.Pin, quote.Token) == null, "edited address");
config["Delivery:Provider"] = "Geoapify";
var local = new DeliveryRoutes(protection, maps, geo);
Check(local.Read(settings, cart, address, match.Pin, quote.Token) == null, "provider changed");
config["Delivery:Provider"] = "GrabMaps";
foreach (var mode in new[] { "ambiguous", "estimated", "wrong number", "empty", "offline", "malformed" })
{
    mock.Mode = mode;
    Check((await lookup.Find(address, ct)).Pin == null, mode);
}
foreach (var mode in new[] { "offline", "malformed", "too far", "zero", "wrong unit" })
{
    mock.Mode = mode;
    Check((await routes.Calculate(settings, cart, address, match.Pin, ct)).Token == null, "route " + mode);
}
config["GrabMaps:ApiKey"] = null;
mock.Mode = "ok";
Check((await lookup.Find(address, ct)).Pin == null, "missing key");

config["Delivery:Provider"] = "Geoapify";
config["Geoapify:ApiKey"] = "fixture";
var geoRoutes = new DeliveryRoutes(protection, maps, geo);
Check(geoRoutes.Read(settings, cart, address, match.Pin, quote.Token) == null, "Grab quote rejected by Geoapify");
var gps = await geo.Reverse("106.710000,10.810000", ct);
Check(gps is { Pin: "106.710000,10.810000", Label: "12/3 Nguyễn Huệ, Quận 1" }, "GPS keeps exact position");
Check(await geo.Reverse("10.81,106.71", ct) == null, "GPS rejects reversed coordinates");
foreach (var mode in new[] { "foreign", "distant", "offline", "malformed", "district" })
{
    mock.Mode = mode;
    Check(await geo.Reverse("106.710000,10.810000", ct) == null, "GPS " + mode);
}
mock.Mode = "ok";
var geoMatch = await lookup.Find(address, ct);
Check(geoMatch.Pin == "106.710000,10.810000", "Geoapify house and alley");
Check((await lookup.Find(address + ", P. Sài Gòn, TP.HCM", ct)).Pin == geoMatch.Pin, "ward and city");
Check((await lookup.Find("12/3 Dương Nguyễn Huệ", ct)).Pin == null, "preserve Dương");
Check((await lookup.Find("12/3/4 Nguyễn Huệ", ct)).Pin == null, "nested alley");
Check((await lookup.Find("3/12 Nguyễn Huệ", ct)).Pin == null, "reversed alley");
Check((await lookup.Find(address + " Nguyễn Huệ", ct)).Pin == null, "street is not a district");
mock.Mode = "low";
Check((await lookup.Find(address, ct)).Pin == null, "low confidence alley");
mock.Mode = "ok";
Check((await lookup.Find(address + ", Quận 3", ct)).Pin == null, "wrong district");
Check((await lookup.Find("Chợ Bến Thành", ct)).Pin != null, "Geoapify POI");
var geoQuote = await geoRoutes.Calculate(settings, cart, address, geoMatch.Pin, ct);
Check(geoRoutes.Read(settings, cart, address, geoMatch.Pin, geoQuote.Token)?.Meters == 3400, "Geoapify meters");
foreach (var mode in new[] { "ambiguous", "street", "wrong number", "foreign", "offline", "malformed" })
{
    mock.Mode = mode;
    Check((await lookup.Find(address, ct)).Pin == null, "Geoapify " + mode);
}
foreach (var mode in new[] { "offline", "malformed", "too far", "zero", "wrong unit" })
{
    mock.Mode = mode;
    Check((await geoRoutes.Calculate(settings, cart, address, geoMatch.Pin, ct)).Token == null, "Geoapify route " + mode);
}
mock.Mode = "429";
Check((await lookup.Find(address, ct)).Error?.Contains("giới hạn") == true, "Geoapify rate limit");
mock.Mode = "ok";
Check((await lookup.Find(address, ct)).Pin == null, "Geoapify cooldown");

return 0;

sealed class PublicApi : IHttpClientFactory, IDisposable
{
    private readonly HttpClientHandler handler = new() { AllowAutoRedirect = false };
    public HttpClient CreateClient(string name) => new(handler, false) { Timeout = TimeSpan.FromSeconds(7) };
    public void Dispose() => handler.Dispose();
}

sealed class Mock : HttpMessageHandler, IHttpClientFactory
{
    public string Mode = "ok";
    public HttpClient CreateClient(string name) => new(this, false);
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        var url = req.RequestUri!;
        if (url.Host == "api.geoapify.com")
        {
            if (req.Method != HttpMethod.Get || !url.Query.EndsWith("&apiKey=fixture")) throw new Exception("Unexpected Geoapify request");
            if (Mode == "429") return new(HttpStatusCode.TooManyRequests);
            if (Mode == "offline") throw new HttpRequestException();
            if (Mode == "malformed") return new(HttpStatusCode.OK) { Content = new StringContent("{}") };
            object data;
            if (url.AbsolutePath == "/v1/geocode/reverse")
            {
                if (!url.Query.Contains("lon=106.710000&lat=10.810000")) throw new Exception("GPS coordinate order");
                data = new { results = new[] { new {
                    country_code = Mode == "foreign" ? "us" : "vn", distance = Mode == "distant" ? 250 : 12,
                    formatted = "12/3 Nguyễn Huệ, Quận 1", result_type = Mode == "district" ? "district" : "building",
                    lon = 106.7101, lat = 10.8101
                } } };
            }
            else if (url.AbsolutePath == "/v1/geocode/search")
            {
                var poi = Uri.UnescapeDataString(url.Query).Contains("Chợ Bến Thành");
                object Point(double x) => new {
                    country_code = Mode == "foreign" ? "us" : "vn", name = poi ? "Chợ Bến Thành" : "",
                    result_type = poi ? "amenity" : Mode == "street" ? "street" : "building",
                    rank = new { confidence = Mode == "low" ? 0.09 : 1.0 }, suburb = "Phường Sài Gòn", city = "Thành phố Hồ Chí Minh",
                    street = "Đường Nguyễn Huệ", housenumber = Mode == "wrong number" ? "12" : "12/3",
                    formatted = poi ? "Chợ Bến Thành, Quận 1" : "12/3 Nguyễn Huệ, Quận 1", lon = x, lat = 10.81
                };
                data = new { results = Mode == "ambiguous" ? new[] { Point(106.71), Point(106.72) } : new[] { Point(106.71) } };
            }
            else
            {
                if (url.AbsolutePath != "/v1/routing" ||
                    !Uri.UnescapeDataString(url.Query).Contains("waypoints=10.8,106.7|10.810000,106.710000&mode=drive")) throw new Exception("Reversed coordinates");
                data = new { features = new[] { new { properties = new {
                    distance_units = Mode == "wrong unit" ? "miles" : "meters",
                    distance = Mode switch { "too far" => 6000, "zero" => 0, _ => 3400 }
                } } } };
            }
            return new(HttpStatusCode.OK) { Content = JsonContent.Create(data) };
        }
        if (req.Method != HttpMethod.Post || url.Query != "?key=fixture") throw new Exception("Unexpected request");
        if (Mode == "offline") return new(HttpStatusCode.ServiceUnavailable);
        if (Mode == "malformed") return new(HttpStatusCode.OK) { Content = new StringContent("{}") };
        var body = await req.Content!.ReadFromJsonAsync<JsonElement>(ct);
        object result;
        if (url.AbsolutePath == "/places/v0/indexes/test/search/text")
        {
            if (body.GetProperty("FilterCountries")[0].GetString() != "VNM") throw new Exception("Country");
            object Place(double x) => new { Place = new {
                Country = "VNM", Street = "Đường Nguyễn Huệ", Label = "12/3 Nguyễn Huệ, Quận 1, Hồ Chí Minh",
                AddressNumber = Mode == "wrong number" ? "12" : "12/3", Interpolated = Mode == "estimated",
                Geometry = new { Point = new[] { x, 10.81 } }
            }};
            object[] results = Mode switch { "empty" => [], "ambiguous" => [Place(106.71), Place(106.72)], _ => [Place(106.71)] };
            result = new { Summary = new { DataSource = "Grab" }, Results = results };
        }
        else
        {
            if (url.AbsolutePath != "/routes/v0/calculators/test/calculate/route" ||
                body.GetProperty("DeparturePosition")[0].GetDouble() != 106.7 ||
                body.GetProperty("DestinationPosition")[1].GetDouble() != 10.81) throw new Exception("Unexpected route");
            result = new { Summary = new { DataSource = "Grab", DistanceUnit = Mode == "wrong unit" ? "Miles" : "Kilometers",
                Distance = Mode switch { "too far" => 6, "zero" => 0, _ => 3.4 } } };
        }
        return new(HttpStatusCode.OK) { Content = JsonContent.Create(result, options: new JsonSerializerOptions()) };
    }
}
