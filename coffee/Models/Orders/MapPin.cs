using System.Globalization;

namespace CafeDuaHau.Models;

public static class MapPin
{
    // Stored as longitude,latitude.
    public static bool Valid(string? pin)
    {
        if (pin == null || pin.Length > 48 || pin.Any(c => !char.IsAsciiDigit(c) && c is not ('.' or ','))) return false;
        var parts = pin.Split(',');
        return parts.Length == 2 &&
            double.TryParse(parts[0], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var lon) &&
            double.TryParse(parts[1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var lat) &&
            lon is >= 102 and <= 110 && lat is >= 8 and <= 24;
    }
}
