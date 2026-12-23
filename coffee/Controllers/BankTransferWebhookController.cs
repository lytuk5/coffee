using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

[ApiController]
[Route("webhooks/sepay")]
public partial class BankTransferWebhookController(
    BankTransfer bankTransfer, OrderRepository orders) : ControllerBase
{
    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("bank-webhook")]
    [IgnoreAntiforgeryToken]
    [RequestSizeLimit(16384)]
    public IActionResult Receive([FromBody] SePayTransfer transfer)
    {
        if (string.IsNullOrWhiteSpace(bankTransfer.WebhookApiKey))
            return NotFound();

        if (!AuthenticationHeaderValue.TryParse(Request.Headers.Authorization.ToString(), out var auth) ||
            !auth.Scheme.Equals("Apikey", StringComparison.OrdinalIgnoreCase) || auth.Parameter is null ||
            !CryptographicOperations.FixedTimeEquals(
                SHA256.HashData(Encoding.UTF8.GetBytes(auth.Parameter)),
                SHA256.HashData(Encoding.UTF8.GetBytes(bankTransfer.WebhookApiKey))))
            return Unauthorized();

        if (transfer.TransferType is not ("in" or "out"))
            return Ok(new { success = true });

        if (transfer.Id <= 0 || transfer.TransferAmount <= 0 || transfer.TransferAmount > int.MaxValue ||
            transfer.TransferAmount != decimal.Truncate(transfer.TransferAmount) ||
            string.IsNullOrWhiteSpace(transfer.AccountNumber))
            return BadRequest();

        // SePay records bank time in Vietnam, with second precision.
        DateTime? paidUtc = null;
        if (DateTime.TryParseExact(transfer.TransactionDate, "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var local) && local.Year >= 2000)
            paidUtc = new DateTimeOffset(local, TimeSpan.FromHours(7)).UtcDateTime;

        if (transfer.TransferType == "out")
        {
            var matches = RefundMemo().Matches(transfer.Content ?? "");
            if (matches.Count > 0)
                orders.MatchRefund(matches[0].Value.ToUpperInvariant(), null, transfer.Id, transfer.AccountNumber.Trim(),
                    transfer.Gateway, (int)transfer.TransferAmount, paidUtc, transfer.ReferenceCode?.Trim(), matches.Count > 1);
            return Ok(new { success = true });
        }

        var codes = OrderCode().Matches($"{transfer.Content} {transfer.Code}")
            .Select(m => m.Groups[1].Value.ToLowerInvariant()).Distinct().ToArray();
        var orderId = codes.Length == 1 ? codes[0] : null;
        orders.RecordBankTransfer(orderId, transfer.AccountNumber.Trim(), (int)transfer.TransferAmount, transfer.Id, transfer.Gateway, paidUtc);

        return Ok(new { success = true });
    }

    [GeneratedRegex(@"(?<![a-z0-9])DH-?([a-f0-9]{32})(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OrderCode();

    [GeneratedRegex(@"(?<![a-z0-9])HT[A-F0-9]{18}(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RefundMemo();

    public sealed record SePayTransfer(long Id, string? TransferType, decimal TransferAmount, string? AccountNumber, string? Content,
        string? Gateway, string? TransactionDate, string? Code, string? ReferenceCode = null);
}
