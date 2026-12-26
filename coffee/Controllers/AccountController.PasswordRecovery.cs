using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

public partial class AccountController
{
    private const string ResetSessionKey = "CustomerPasswordReset";

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ForgotPassword(string? userName, string? returnUrl, bool startOver = false)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination(returnUrl, User.IsInRole("Admin"));

        if (!startOver && GetResetId() != Guid.Empty)
            return AccountView(nameof(ResetPassword), new ResetPasswordForm { ReturnUrl = returnUrl });

        return AccountView(nameof(ForgotPassword), new ForgotPasswordForm { UserName = userName ?? "", ReturnUrl = returnUrl });
    }

    [HttpPost]
    [EnableRateLimiting("password-reset-send")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordForm form, [FromServices] PasswordResetRequests requests,
        [FromServices] PasswordResetSms sms, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination(form.ReturnUrl, User.IsInRole("Admin"));
        if (!ModelState.IsValid)
            return AccountView(nameof(ForgotPassword), form);
        if (!sms.Configured || requests.SmsUnavailable)
        {
            ModelState.AddModelError("", "Dịch vụ SMS đang tạm gián đoạn. Vui lòng thử lại sau.");
            return AccountView(nameof(ForgotPassword), form);
        }

        var previousId = GetResetId();
        var id = Guid.NewGuid();
        var normalized = form.UserName.Trim().ToUpperInvariant();
        var now = DateTime.UtcNow;
        var customer = await database.CustomerAccounts.AsNoTracking().SingleOrDefaultAsync(account =>
            account.NormalizedUserName == normalized && account.PhoneNumber == form.PhoneNumber &&
            (!account.IsLocked || account.LockedUntilUtc <= now) &&
            account.ExternalProvider == null && account.PasswordHash != "");

        if (customer is not null && requests.TryReserveSend(customer.PhoneNumber!))
        {
            var verificationSid = await sms.SendAsync(form.PhoneNumber, cancellationToken);
            if (!string.IsNullOrEmpty(verificationSid))
            {
                requests.Add(new(id, customer.Id, form.PhoneNumber, customer.PasswordHash, verificationSid));
                requests.Remove(previousId);
            }
        }

        if (requests.Get(id) is not null || previousId == Guid.Empty)
            HttpContext.Session.SetString(ResetSessionKey, id.ToString());
        return RedirectToAction(nameof(ForgotPassword), new { returnUrl = form.ReturnUrl });
    }

    [HttpPost]
    [EnableRateLimiting("password-reset-check")]
    public async Task<IActionResult> ResetPassword(ResetPasswordForm form, [FromServices] PasswordResetRequests requests,
        [FromServices] PasswordResetSms sms, CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination(form.ReturnUrl, User.IsInRole("Admin"));

        if (!ModelState.IsValid)
            return AccountView(nameof(ResetPassword), form);

        var request = requests.Get(GetResetId());
        if (request is null || !await sms.VerifyAsync(request.VerificationSid, form.Code, cancellationToken))
        {
            ModelState.AddModelError("", "Mã SMS không đúng hoặc đã hết hạn. Bạn có thể yêu cầu mã mới.");
            return AccountView(nameof(ResetPassword), form);
        }

        var passwordHash = new PasswordHasher<CustomerAccount>().HashPassword(new CustomerAccount { Id = request.CustomerId }, form.Password);
        var now = DateTime.UtcNow;
        var updated = await database.CustomerAccounts
            .Where(account => account.Id == request.CustomerId && account.PasswordHash == request.PasswordHash &&
                account.PhoneNumber == request.PhoneNumber && (!account.IsLocked || account.LockedUntilUtc <= now) &&
                account.ExternalProvider == null)
            .ExecuteUpdateAsync(change => change
                .SetProperty(account => account.PasswordHash, passwordHash)
                .SetProperty(account => account.LoginVersion, account => account.LoginVersion + 1));

        requests.Remove(request.Id);
        HttpContext.Session.Remove(ResetSessionKey);
        if (updated != 1)
            return RedirectToAction(nameof(ForgotPassword), new { returnUrl = form.ReturnUrl });

        chat.Disconnect(request.CustomerId.ToString("N"));
        TempData["PasswordResetSuccess"] = "Đã đổi mật khẩu. Hãy đăng nhập bằng mật khẩu mới.";
        return RedirectToAction(nameof(Login), new { returnUrl = form.ReturnUrl });
    }

    private Guid GetResetId() =>
        Guid.TryParse(HttpContext.Session.GetString(ResetSessionKey), out var id) ? id : Guid.Empty;
}
