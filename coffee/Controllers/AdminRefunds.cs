using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;

namespace CafeDuaHau.Controllers;

public sealed record RefundQrPage(string Id, RefundRecipient Payee, int Amount, string Memo, string Image);

public partial class AdminOrdersController
{
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult IssueRefund([FromForm] string id, [FromForm] string memo, [FromForm] int amount,
        [FromForm] bool verified, [FromForm] bool reopen = false)
    {
        if (ModelState.IsValid && verified && orders.IssueRefund(id, memo, amount, User.Identity?.Name ?? "Admin", reopen) is { } qr)
        {
            var png = QRCoder.PngByteQRCodeHelper.GetQRCode(qr.Payload, QRCoder.QRCodeGenerator.ECCLevel.M, 6);
            return View(new RefundQrPage(id, qr.Payee, qr.Amount, qr.Memo, Convert.ToBase64String(png)));
        }
        TempData["Error"] = "Không cấp QR. Kiểm tra tài khoản, trạng thái đơn và nhật ký trước khi chuyển.";
        return RedirectToAction(nameof(Operations), new { tab = "refunds" });
    }

    [HttpPost]
    public IActionResult MarkRefundSent([FromForm] string memo, [FromForm] bool verified)
    {
        var ok = ModelState.IsValid && verified && orders.MatchRefund(memo, User.Identity?.Name ?? "Admin");
        TempData[ok ? "Success" : "Error"] = ok
            ? "Đã lưu xác nhận. Đơn chuyển sang Đã hoàn khi khớp giao dịch tiền ra."
            : "Kiểm tra nhật ký và sao kê. Không chuyển lại tiền.";
        return RedirectToAction(nameof(Operations), new { tab = "refunds" });
    }
}
