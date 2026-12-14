using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PaymentSettingsController(CafeDbContext database) : Controller
{
    private const int MaxImageSize = 2 * 1024 * 1024;

    [HttpGet]
    public IActionResult Index()
    {
        var model = database.PaymentSettings.AsNoTracking().Where(settings => settings.Id == 1)
            .Select(settings => new PaymentSettingsForm
            {
                BankName = settings.BankName, BankCode = settings.BankCode,
                AccountNumber = settings.AccountNumber, AccountName = settings.AccountName,
                HasImage = settings.ReferenceImage != null
            }).Single();
        return View(model);
    }

    [HttpPost]
    [RequestSizeLimit(MaxImageSize + 65536)]
    public async Task<IActionResult> Index(PaymentSettingsForm model, CancellationToken cancellationToken)
    {
        var settings = await database.PaymentSettings.SingleAsync(item => item.Id == 1, cancellationToken);
        model.HasImage = settings.ReferenceImage is not null;
        if (model.AccountNumber == "00000000")
            ModelState.AddModelError(nameof(model.AccountNumber), "Đây là số tài khoản mô phỏng. Hãy nhập tài khoản nhận tiền thật.");
        if (!ModelState.IsValid)
            return View(model);

        if (model.ReferenceImage is { } image)
        {
            using var content = new MemoryStream();
            if (image.Length is > 0 and <= MaxImageSize)
                await image.CopyToAsync(content, cancellationToken);
            var original = content.ToArray();
            if (original.Length == 0 || !MenuPhotoThumbnail.TryCreate(original, out var thumbnail))
            {
                ModelState.AddModelError(nameof(model.ReferenceImage), "Chọn ảnh PNG, JPEG hoặc WebP dưới 2 MB.");
                return View(model);
            }
            settings.ReferenceImage = thumbnail.Length == 0 ? original : thumbnail;
        }

        settings.BankName = model.BankName.Trim();
        settings.BankCode = model.BankCode.Trim();
        settings.AccountNumber = model.AccountNumber.Trim();
        settings.AccountName = model.AccountName.Trim();
        await database.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã lưu tài khoản nhận chuyển khoản cho các đơn mới.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult ReferenceImage()
    {
        var image = database.PaymentSettings.Where(settings => settings.Id == 1)
            .Select(settings => settings.ReferenceImage).Single();
        if (image == null)
            return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        var type = image[0] == 0xff ? "image/jpeg" : image[0] == 0x89 ? "image/png" : "image/webp";
        return File(image, type);
    }
}
