namespace CafeDuaHau.Services;

public static class Privacy
{
    public static string Phone(string? number) => number is { Length: > 4 } ? "•••• ••" + number[^4..] : "••••";

    public static string OrderPhone(string? number) =>
        number is { Length: 10 } && number.All(char.IsAsciiDigit) ? number[..2] + "*****" + number[^3..] : "*****";

    public static string OrderName(string? name)
    {
        var parts = (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? "***" : string.Join(" ", parts.Select(part =>
            part.Length > 1 && char.IsLetter(part[0]) ? part[0] + "***" : "***"));
    }

    public static string OrderArea(string address)
    {
        // Only expose administrative areas. A free-text street can also contain contact details.
        var areas = address.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).Select(part => System.Text.RegularExpressions.Regex.Replace(part,
                @"^(?<abbr>tp|tx|p|q|h|x)(?:\.\s*|\s+|(?=\d))", m =>
                (m.Groups["abbr"].Value.ToLowerInvariant() switch
                {
                    "p" => "Phường", "q" => "Quận", "x" => "Xã", "h" => "Huyện",
                    "tx" => "Thị xã", _ => "Thành phố"
                }) + " ", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            .Where(part => System.Text.RegularExpressions.Regex.IsMatch(part,
                @"^(?:phường|xã|quận|huyện|thị xã|thành phố|tỉnh|tp\.?) (?:[\p{L}\p{M} ]{2,45}|[0-9]{1,2})$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase)).Take(3);
        return string.Join(", ", areas.Prepend("***"));
    }
}
