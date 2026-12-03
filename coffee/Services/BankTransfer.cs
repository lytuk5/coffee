namespace CafeDuaHau.Services;

public sealed class BankTransfer
{
    public string BankName { get; init; } = "";
    public string AccountNumber { get; init; } = "";
    public string AccountName { get; init; } = "";

    public bool IsAvailable => !string.IsNullOrWhiteSpace(BankName) &&
        !string.IsNullOrWhiteSpace(AccountNumber) && !string.IsNullOrWhiteSpace(AccountName);
}
