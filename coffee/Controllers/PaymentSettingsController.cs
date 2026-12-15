using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PaymentSettingsController(CafeDbContext database, IHostEnvironment environment, BankTransfer transfer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var saved = await database.PaymentSettings.AsNoTracking().Where(s => s.Id == 1)
            .Select(s => new { s.BankName, s.BankCode, s.AccountNumber, s.AccountName, HasImage = s.ReferenceImage != null })
            .SingleAsync(cancellationToken);
        ViewData["HasImage"] = saved.HasImage;
        ViewData["LastMatch"] = await database.Orders.AsNoTracking()
            .Where(o => o.BankTransferTransactionId != null && o.BankTransferBankCode == saved.BankCode &&
                o.BankTransferAccountNumber == saved.AccountNumber && !o.BankTransferDemo)
            .MaxAsync(o => o.TransferConfirmedAtUtc, cancellationToken);
        var bank = QrBanks.All.FirstOrDefault(b => b.Code.Equals(saved.BankCode, StringComparison.OrdinalIgnoreCase)
            || b.Bin == saved.BankCode || b.Name.Equals(saved.BankCode, StringComparison.OrdinalIgnoreCase));
        if (bank == null && !string.IsNullOrWhiteSpace(saved.BankCode))
            ViewData["PreviousBank"] = saved.BankName;

        // Only offer a draft for the two local Visual Studio profiles. Never trust demo data for checkout.
        var connection = database.Database.GetDbConnection();
        if (environment.IsDevelopment() && !transfer.Demo && !transfer.IsAvailable &&
            string.IsNullOrEmpty(saved.AccountNumber) && !saved.HasImage &&
            connection.Database == "CafeDuaHau" &&
            connection.DataSource.Equals(@"(localdb)\MSSQLLocalDB", StringComparison.OrdinalIgnoreCase))
        {
            var draft = await DemoDraft(cancellationToken);
            if (draft != null)
            {
                ViewData["DemoDraft"] = true;
                return View(draft);
            }
        }

        return View(new PaymentSettingsForm
        {
            BankName = bank?.Name ?? "",
            AccountNumber = saved.AccountNumber,
            AccountName = saved.AccountName
        });
    }

    private async Task<PaymentSettingsForm?> DemoDraft(CancellationToken token)
    {
        var options = new DbContextOptionsBuilder<CafeDbContext>()
            .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=CafeDuaHauTest_WebDemo;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3")
            .Options;
        await using var demo = new CafeDbContext(options);
        try
        {
            return await demo.PaymentSettings.AsNoTracking()
                .Where(s => s.Id == 1 && s.BankCode != "" && s.AccountNumber != "")
                .Select(s => new PaymentSettingsForm
                {
                    BankName = s.BankName, AccountNumber = s.AccountNumber, AccountName = s.AccountName
                }).SingleOrDefaultAsync(token);
        }
        catch (Microsoft.Data.SqlClient.SqlException)
        {
            // A new installation may have no demo database.
            return null;
        }
    }

    [HttpGet]
    public async Task<IActionResult> ReferenceImage(CancellationToken token)
    {
        var bytes = await database.PaymentSettings.Where(s => s.Id == 1).Select(s => s.ReferenceImage).SingleAsync(token);
        if (bytes is not { Length: > 0 }) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(bytes, bytes[0] == 0xff ? "image/jpeg" : bytes[0] == 0x89 ? "image/png" : "image/webp");
    }

    [HttpPost, RequestSizeLimit(BankQrReader.MaxBytes + 65536)]
    public async Task<IActionResult> Scan(IFormFile? referenceImage, CancellationToken token)
    {
        var scan = referenceImage == null ? null : await BankQrReader.ReadAsync(referenceImage, token);
        if (scan == null) return BadRequest();
        return Json(new { account = scan.Account, aliasBank = scan.AliasBank });
    }

    [HttpPost, RequestSizeLimit(BankQrReader.MaxBytes + 65536)]
    public async Task<IActionResult> Index(PaymentSettingsForm model, CancellationToken cancellationToken)
    {
        var bank = QrBanks.All.FirstOrDefault(b => b.Name == model.BankName);
        if (bank == null && !string.IsNullOrWhiteSpace(model.BankName))
            ModelState.AddModelError(nameof(model.BankName), "Vui lòng chọn ngân hàng trong danh sách.");
        if (model.AccountNumber == "00000000")
            ModelState.AddModelError(nameof(model.AccountNumber), "Đây là số tài khoản mô phỏng. Hãy nhập tài khoản nhận tiền thật.");
        var settings = await database.PaymentSettings.SingleAsync(s => s.Id == 1, cancellationToken);
        ViewData["HasImage"] = settings.ReferenceImage != null;
        if (model.ReferenceImage is { } file)
        {
            var scan = await BankQrReader.ReadAsync(file, cancellationToken);
            if (scan == null)
                ModelState.AddModelError(nameof(model.ReferenceImage), "Chọn ảnh PNG, JPG hoặc WebP hợp lệ, tối đa 2 MB.");
            else if (scan.AliasBank != null && scan.AliasBank != model.BankName)
                ModelState.AddModelError(nameof(model.BankName), "Ngân hàng đã chọn không khớp với mã QR.");
            else if (scan.Account is { } account && (account.BankName != model.BankName || account.AccountNumber != model.AccountNumber))
                ModelState.AddModelError(nameof(model.ReferenceImage), "Thông tin không khớp với mã QR. Hãy chọn lại ảnh và kiểm tra tài khoản.");
            else
                settings.ReferenceImage = scan.Image;
        }
        else if (settings.ReferenceImage != null && (settings.BankName != model.BankName || settings.AccountNumber != model.AccountNumber))
            ModelState.AddModelError(nameof(model.ReferenceImage), "Hãy tải ảnh mới để đổi tài khoản nhận tiền.");

        if (!ModelState.IsValid || bank == null)
        {
            if (model.ReferenceImage != null) ModelState.AddModelError("", "Ảnh chưa được lưu. Vui lòng chọn lại ảnh sau khi sửa thông tin.");
            return View(model);
        }

        settings.BankName = bank.Name;
        settings.BankCode = bank.Code;
        settings.AccountNumber = model.AccountNumber.Trim();
        settings.AccountName = model.AccountName.Trim();
        await database.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã lưu tài khoản nhận tiền cho các đơn mới.";
        return RedirectToAction(nameof(Index));
    }
}
