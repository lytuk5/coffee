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

    public bool IsAvailable => !string.IsNullOrWhiteSpace(BankName) &&
        !string.IsNullOrWhiteSpace(AccountNumber) && !string.IsNullOrWhiteSpace(AccountName);

    public BankTransfer ForCheckout(CafeDbContext database, IHostEnvironment environment)
    {
        if (Demo)
            return environment.IsDevelopment() ? DemoRecipient : new BankTransfer();

        var saved = database.PaymentSettings.AsNoTracking()
            .Where(settings => settings.Id == 1 && settings.BankCode != "")
            .Select(settings => new BankTransfer
            {
                BankName = settings.BankName,
                BankCode = settings.BankCode,
                AccountNumber = settings.AccountNumber,
                AccountName = settings.AccountName
            }).SingleOrDefault();
        return saved ?? (IsAvailable || !environment.IsDevelopment() ? this : DemoRecipient);
    }

    private static readonly BankTransfer DemoRecipient = new()
    {
        BankName = "Ngân hàng mô phỏng",
        AccountNumber = "00000000",
        AccountName = "DUA HAU COFFEE DEMO",
        Demo = true
    };
}
