namespace CafeDuaHau.Models;

public sealed class PaymentSettings
{
    public int Id { get; set; } = 1;
    public string BankName { get; set; } = "";
    public string BankCode { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string AccountName { get; set; } = "";
    public byte[]? ReferenceImage { get; set; }
}
