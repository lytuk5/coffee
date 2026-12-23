using SkiaSharp;
using ZXing;
using ZXing.Common;

namespace CafeDuaHau.Services;

public static class BankQrReader
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public sealed record Recipient(string BankName, string AccountNumber);
    public sealed record Scan(byte[] Image, Recipient? Account, string? AliasBank);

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
        var parsed = codes is { Length: 1 } ? ParseRecipient(codes[0].Text) : null;
        if (parsed != null && !parsed.AccountNumber.All(char.IsAsciiDigit))
            return new Scan(bytes, null, parsed.BankName);
        return new Scan(bytes, parsed, null);
    }

    // VietQR NAPAS account transfer. Discard the source amount and transfer message.
    public static string? PaymentPayload(CafeDuaHau.Models.Order order, string? refundMemo = null)
    {
        var bank = QrBanks.All.FirstOrDefault(b => b.Code.Equals(order.BankTransferBankCode, StringComparison.OrdinalIgnoreCase)
            || b.Bin == order.BankTransferBankCode || b.Name.Equals(order.BankTransferBankCode, StringComparison.OrdinalIgnoreCase));
        var number = order.BankTransferAccountNumber;
        if (bank == null || number is not { Length: >= 3 and <= 19 } || !number.All(char.IsAsciiDigit)
            || order.TotalAmount <= 0 || order.Id.Length != 32 || !order.Id.All(Uri.IsHexDigit)) return null;
        static string Field(string tag, string value) => FormattableString.Invariant($"{tag}{value.Length:D2}{value}");
        var recipient = Field("00", bank.Bin) + Field("01", number);
        var merchant = Field("00", "A000000727") + Field("01", recipient) + Field("02", "QRIBFTTA");
        var data = "000201010212" + Field("38", merchant) + "5303704"
            + Field("54", order.TotalAmount.ToString(System.Globalization.CultureInfo.InvariantCulture))
            + "5802VN" + Field("62", Field("08", refundMemo ?? order.BankTransferReference)) + "6304";
        return data + Checksum(data);
    }

    private static string Checksum(string data)
    {
        ushort crc = 0xffff;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(data))
        {
            crc ^= (ushort)(b << 8);
            for (var i = 0; i < 8; i++)
                crc = (ushort)((crc << 1) ^ ((crc & 0x8000) != 0 ? 0x1021 : 0));
        }
        return crc.ToString("X4");
    }

    private static Recipient? ParseRecipient(string text)
    {
        if (text.Length < 12 || text[^8..^4] != "6304") return null;
        if (!text.EndsWith(Checksum(text[..^4]), StringComparison.OrdinalIgnoreCase)) return null;
        var root = Fields(text);
        if (root.GetValueOrDefault("00") != "01" || root.GetValueOrDefault("53") != "704" ||
            root.GetValueOrDefault("58") != "VN") return null;
        var merchant = Fields(root.GetValueOrDefault("38", ""));
        if (merchant.GetValueOrDefault("00") != "A000000727" || merchant.GetValueOrDefault("02") != "QRIBFTTA") return null;
        var account = Fields(merchant.GetValueOrDefault("01", ""));
        var bank = QrBanks.All.SingleOrDefault(b => b.Bin == account.GetValueOrDefault("00"));
        var number = account.GetValueOrDefault("01", "");
        return bank != null && number.Length is >= 3 and <= 19 && number.All(char.IsAsciiLetterOrDigit)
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
