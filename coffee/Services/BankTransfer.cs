using CafeDuaHau.Data;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Services;

public sealed class BankTransfer
{
    public string BankName { get; init; } = "";
    public string AccountNumber { get; init; } = "";
    public string AccountName { get; init; } = "";
    public string BankCode { get; init; } = "";
    public bool Demo { get; init; }
    public string WebhookApiKey { get; init; } = "";

    public bool HasWebhook => !string.IsNullOrWhiteSpace(WebhookApiKey);

    public bool CanDisplayPayment(IHostEnvironment environment) =>
        !Demo || environment.IsDevelopment();

    public bool IsAvailable => QrBanks.Matches(BankCode, BankCode) &&
        AccountNumber.Length is >= 3 and <= 19 && AccountNumber.All(char.IsAsciiDigit) &&
        !string.IsNullOrWhiteSpace(BankName) &&
        !string.IsNullOrWhiteSpace(AccountNumber) && !string.IsNullOrWhiteSpace(AccountName);

    public BankTransfer ForCheckout(CafeDbContext database, IHostEnvironment environment)
    {
        if (!CanDisplayPayment(environment)) return new BankTransfer();


        var saved = database.PaymentSettings.AsNoTracking()
            .Where(settings => settings.Id == 1 && settings.BankCode != "")
            .Select(settings => new BankTransfer
            {
                BankName = settings.BankName,
                BankCode = settings.BankCode,
                AccountNumber = settings.AccountNumber,
                AccountName = settings.AccountName
            }).SingleOrDefault();
        return saved ?? new BankTransfer
        {
            BankName = BankName, BankCode = BankCode, AccountNumber = AccountNumber, AccountName = AccountName
        };
    }
}
