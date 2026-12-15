using System.Security.Cryptography;
using System.Text;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using OtpNet;

namespace CafeDuaHau.Services;

public sealed record SecurityEvent(DateTime OccurredUtc, string Actor, string Activity, string Outcome);
public sealed record FactorSetup(string? Image, string? Token, string? Recovery, bool Enabled);

public sealed class AccountSecurity(CafeDbContext db, IDataProtectionProvider provider)
{
    private readonly IDataProtector secrets = provider.CreateProtector("Coffee.Admin.Totp.v1");
    private readonly ITimeLimitedDataProtector pending =
        provider.CreateProtector("Coffee.Admin.Enrollment.v1").ToTimeLimitedDataProtector();

    private string? Secret(int id) => db.Database.SqlQuery<string>(
        $"SELECT ProtectedSecret AS [Value] FROM AdminFactors WHERE AdminId={id}").SingleOrDefault();

    public bool Enabled(int id) => Secret(id) != null;

    public FactorSetup Begin(AdminAccount admin)
    {
        var key = Base32Encoding.ToString(RandomNumberGenerator.GetBytes(20));
        var uri = $"otpauth://totp/DuaHauCoffee:admin?secret={key}&issuer=DuaHauCoffee";
        var png = QRCoder.PngByteQRCodeHelper.GetQRCode(uri, QRCoder.QRCodeGenerator.ECCLevel.M, 6);
        var token = pending.Protect($"{admin.Id}:{admin.LoginVersion}:{key}", TimeSpan.FromMinutes(5));
        return new(Convert.ToBase64String(png), token, null, false);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
    private static bool Check(string key, string code, out long step) =>
        new Totp(Base32Encoding.ToBytes(key)).VerifyTotp(code, out step, new VerificationWindow(1, 1));

    public string? Enable(AdminAccount admin, string token, string code)
    {
        string data;
        try { data = pending.Unprotect(token); }
        catch (CryptographicException) { return null; }
        var prefix = $"{admin.Id}:{admin.LoginVersion}:";
        if (!data.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var key = data[prefix.Length..];
        if (!Check(key, code, out var step)) return null;
        var recovery = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        using var tx = db.Database.BeginTransaction();
        if (!Bump(admin) || Enabled(admin.Id)) return null;
        db.Database.ExecuteSqlInterpolated($"""
            INSERT INTO AdminFactors(AdminId,ProtectedSecret,LastStep,RecoveryHash)
            VALUES({admin.Id},{secrets.Protect(key)},{step},{Hash(recovery)})
            """);
        tx.Commit();
        return recovery;
    }

    private bool Bump(AdminAccount admin) =>
        db.AdminAccounts.Where(a => a.Id == admin.Id && a.LoginVersion == admin.LoginVersion)
            .ExecuteUpdate(u => u.SetProperty(a => a.LoginVersion, a => a.LoginVersion + 1)) == 1;

    public bool Verify(int id, string? input)
    {
        var secret = Secret(id);
        if (secret == null) return true;
        var code = input?.Trim() ?? "";
        if (code.Length == 32)
            return db.Database.ExecuteSqlInterpolated($"""
                UPDATE AdminFactors SET RecoveryHash=NULL
                WHERE AdminId={id} AND RecoveryHash={Hash(code.ToUpperInvariant())}
                """) == 1;
        if (code.Length != 6 || !code.All(char.IsAsciiDigit) ||
            !Check(secrets.Unprotect(secret), code, out var step)) return false;
        return db.Database.ExecuteSqlInterpolated($"""
            UPDATE AdminFactors SET LastStep={step}
            WHERE AdminId={id} AND LastStep < {step} AND ProtectedSecret={secret}
            """) == 1;
    }

    public bool Disable(AdminAccount admin, string code, bool recovered)
    {
        using var tx = db.Database.BeginTransaction();
        if (!Bump(admin) || !Enabled(admin.Id) || (!recovered && !Verify(admin.Id, code))) return false;
        db.Database.ExecuteSqlInterpolated($"DELETE FROM AdminFactors WHERE AdminId={admin.Id}");
        tx.Commit();
        return true;
    }
}
