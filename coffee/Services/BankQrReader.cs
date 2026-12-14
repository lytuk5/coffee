using SkiaSharp;
using ZXing;
using ZXing.Common;

namespace CafeDuaHau.Services;

public static class BankQrReader
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public sealed record Recipient(string BankName, string AccountNumber);
    public sealed record Scan(byte[] Image, Recipient? Account);

    public static async Task<Scan?> ReadAsync(IFormFile file, CancellationToken token)
    {
        if (file.Length is < 1 or > MaxBytes) return null;
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, token);
        var bytes = stream.ToArray();
        using var codec = SKCodec.Create(new MemoryStream(bytes));
        if (codec == null || codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Webp))
            return null;
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > 12_000_000) return null;
        using var bitmap = new SKBitmap(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success) return null;
        var reader = new BarcodeReaderGeneric
        {
            Options = new DecodingOptions { PossibleFormats = new[] { BarcodeFormat.QR_CODE }, TryHarder = true }
        };
        var codes = reader.DecodeMultiple(new RGBLuminanceSource(bitmap.Bytes, info.Width, info.Height,
            RGBLuminanceSource.BitmapFormat.BGRA32));
        return new Scan(bytes, codes is { Length: 1 } ? Parse(codes[0].Text) : null);
    }

    // VietQR NAPAS account transfer. Discard the source amount and transfer message.
    public static Recipient? Parse(string text)
    {
        if (text.Length < 12 || text[^8..^4] != "6304") return null;
        ushort crc = 0xffff;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(text[..^4]))
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
                crc = (ushort)((crc << 1) ^ ((crc & 0x8000) != 0 ? 0x1021 : 0));
        }
        if (!text.EndsWith(crc.ToString("X4"), StringComparison.OrdinalIgnoreCase)) return null;
        var root = Fields(text);
        if (root.GetValueOrDefault("00") != "01" || root.GetValueOrDefault("53") != "704" ||
            root.GetValueOrDefault("58") != "VN") return null;
        var merchant = Fields(root.GetValueOrDefault("38", ""));
        if (merchant.GetValueOrDefault("00") != "A000000727" || merchant.GetValueOrDefault("02") != "QRIBFTTA") return null;
        var account = Fields(merchant.GetValueOrDefault("01", ""));
        var bank = QrBanks.All.SingleOrDefault(b => b.Bin == account.GetValueOrDefault("00"));
        var number = account.GetValueOrDefault("01", "");
        return bank != null && number.Length is >= 3 and <= 19 && number.All(char.IsAsciiDigit)
            ? new Recipient(bank.Name, number) : null;
    }

    private static Dictionary<string, string> Fields(string data)
    {
        var result = new Dictionary<string, string>();
        for (var i = 0; i < data.Length;)
        {
            if (data.Length - i < 4 || !char.IsAsciiDigit(data[i+2]) || !char.IsAsciiDigit(data[i+3])) return [];
            var length = (data[i+2] - '0') * 10 + data[i+3] - '0';
            if (length > data.Length - i - 4 || !result.TryAdd(data.Substring(i, 2), data.Substring(i+4, length))) return [];
            i += 4 + length;
        }
        return result;
    }
}
