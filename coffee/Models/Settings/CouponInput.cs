using System.Globalization;

namespace CafeDuaHau.Models;

public sealed class CouponInput
{
    public string? Code { get; set; }
    public string? Percent { get; set; }
    public bool FreeShipping { get; set; }
    public bool ShowAtCheckout { get; set; }

    // Keep legacy values private. The suffix is only valid on the benefit side of '='.
    internal const string PublicSuffix = ":PUBLIC";
    internal static (string Benefit, bool Visible) SplitBenefit(string value) =>
        value.EndsWith(PublicSuffix, StringComparison.Ordinal)
            ? (value[..^PublicSuffix.Length], true) : (value, false);

    public static List<CouponInput> Read(string? text)
    {
        var rows = new List<CouponInput>();
        foreach (var line in (text ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
            var (value, visible) = SplitBenefit(parts.ElementAtOrDefault(1) ?? "");
            var free = string.Equals(value, "FREESHIP", StringComparison.OrdinalIgnoreCase);
            rows.Add(new() { Code = parts[0], FreeShipping = free, ShowAtCheckout = visible, Percent = free ? null : value });
        }
        return rows;
    }

    public static string? Serialize(List<CouponInput> rows, out string? error)
    {
        var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lines = new List<string>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var code = row.Code?.Trim() ?? "";
            var percent = row.Percent?.Trim() ?? "";
            if (code.Length == 0 && percent.Length == 0 && !row.FreeShipping && !row.ShowAtCheckout) continue;
            var suffix = row.ShowAtCheckout ? PublicSuffix : "";
            var prefix = $"Dòng {i + 1} – ";
            if (code.Length is 0 or > 60 || code.Contains("::") || code.Contains('=') || code.Any(char.IsControl))
                error = prefix + "Nhập mã từ 1 đến 60 ký tự, không chứa dấu = hoặc hai dấu hai chấm liền nhau.";
            else if (!codes.Add(code))
                error = prefix + "Mã này đã có. Mỗi mã chỉ dùng được một lần trong danh sách.";
            else if (row.FreeShipping && percent.Length > 0)
                error = prefix + "Chỉ chọn Freeship hoặc giảm theo phần trăm.";
            else if (row.FreeShipping)
            {
                lines.Add(code + "=FREESHIP" + suffix);
                continue;
            }
            else if (int.TryParse(percent, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) && amount is >= 1 and <= 100)
            {
                lines.Add(code + "=" + amount.ToString(CultureInfo.InvariantCulture) + suffix);
                continue;
            }
            else error = prefix + "Nhập phần trăm từ 1 đến 100 hoặc chọn Freeship.";
            return null;
        }
        var value = string.Join('\n', lines);
        error = value.Length > 4000 ? "Danh sách mã quá dài. Hãy rút gọn hoặc xóa bớt mã." : null;
        return value.Length == 0 || error != null ? null : value;
    }
}
