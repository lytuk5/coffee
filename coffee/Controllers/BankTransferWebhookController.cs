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
    BankTransfer bankTransfer, OrderRepository orders, ILogger<BankTransferWebhookController> logger) : ControllerBase
{
    [HttpPost]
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

        if (transfer.TransferType != "in")
            return Ok(new { success = true });

        if (transfer.Id <= 0 || transfer.TransferAmount <= 0 || transfer.TransferAmount > int.MaxValue ||
            transfer.TransferAmount != decimal.Truncate(transfer.TransferAmount) ||
            string.IsNullOrWhiteSpace(transfer.AccountNumber))
            return BadRequest();

        var codes = OrderCode().Matches(transfer.Content ?? "");
        if (codes.Count == 1)
        {
            var orderId = codes[0].Groups[1].Value.ToLowerInvariant();
            if (!orders.RecordBankTransfer(orderId, transfer.AccountNumber.Trim(), (int)transfer.TransferAmount, transfer.Id))
                logger.LogInformation("SePay transaction {TransactionId} did not update order {OrderId}.", transfer.Id, orderId);
        }

        return Ok(new { success = true });
    }

    [GeneratedRegex(@"(?<![a-z0-9])DH-?([a-f0-9]{32})(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OrderCode();

    public sealed record SePayTransfer(long Id, string? TransferType, decimal TransferAmount, string? AccountNumber, string? Content);
}
