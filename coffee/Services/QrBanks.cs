namespace CafeDuaHau.Services;

// Supported entries from https://vietqr.app/banks.json (2026-12-14).
// Keep the mapping server-side so a submitted code cannot override the selected bank.
public static class QrBanks
{
    public static bool Matches(string? code, string? gateway)
    {
        static string Normalize(string? s) => string.Concat((s ?? "").Where(char.IsLetterOrDigit)).ToUpperInvariant();
        var name = Normalize(gateway);
        return All.Any(bank => (bank.Code == code || bank.Bin == code || Normalize(bank.Name) == Normalize(code))
            && (Normalize(bank.Name) == name || bank.Code == name || bank.Bin == name));
    }

    public sealed record Bank(string Name, string Code, string Bin);
    public static IReadOnlyList<Bank> All { get; } =
    [
        new("ABBANK", "ABB", "970425"),
        new("ACB", "ACB", "970416"),
        new("Agribank", "VBA", "970405"),
        new("BacABank", "BAB", "970409"),
        new("BIDV", "BIDV", "970418"),
        new("Eximbank", "EIB", "970431"),
        new("HDBank", "HDB", "970437"),
        new("KienLongBank", "KLB", "970452"),
        new("LienVietPostBank", "LPB", "970449"),
        new("MBBank", "MB", "970422"),
        new("MSB", "MSB", "970426"),
        new("OCB", "OCB", "970448"),
        new("PublicBank", "PBVN", "970439"),
        new("Sacombank", "STB", "970403"),
        new("SeABank", "SEAB", "970440"),
        new("ShinhanBank", "SHBVN", "970424"),
        new("Techcombank", "TCB", "970407"),
        new("TPBank", "TPB", "970423"),
        new("VIB", "VIB", "970441"),
        new("VietCapitalBank", "VCCB", "970454"),
        new("Vietcombank", "VCB", "970436"),
        new("VietinBank", "ICB", "970415"),
        new("VPBank", "VPB", "970432"),
    ];
}
