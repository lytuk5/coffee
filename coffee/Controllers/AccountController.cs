using System.Security.Claims;
using System.Text.RegularExpressions;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Controllers;

public partial class AccountController(CafeDbContext database, CartService cart, AccountSecurity security, CafeDuaHau.Hubs.ChatGuard chat) : Controller
{
    [Authorize, HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Profile([FromServices] OrderRepository orders)
    {
        if (User.IsInRole("Admin")) return PartialView("_Profile");
        if (!User.IsInRole("Customer")) return Forbid();
        var id = CustomerIdentity.GetId(User);
        var account = database.CustomerAccounts.Where(c => c.Id == id)
            .Select(c => new { c.PhoneNumber, c.RegistrationBonusPoints }).Single();
        ViewData["Phone"] = Privacy.Phone(account.PhoneNumber);
        ViewData["RegistrationBonusPoints"] = account.RegistrationBonusPoints;
        ViewData["Points"] = orders.GetPoints(id);
        return PartialView("_Profile", database.LoyaltySettings.AsNoTracking().Single());
    }

    [HttpPost, Authorize(Roles = "Customer")]
    public async Task<IActionResult> ClaimBonusNotification(CancellationToken cancellationToken)
    {
        // Only one visible tab may announce the gift. Points were already granted at registration.
        var id = CustomerIdentity.GetId(User);
        var claimed = await database.CustomerAccounts
            .Where(c => c.Id == id && c.RegistrationBonusPoints > 0 && !c.RegistrationBonusNotified)
            .ExecuteUpdateAsync(update => update.SetProperty(c => c.RegistrationBonusNotified, true), cancellationToken);
        return Json(claimed == 1);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination(returnUrl, User.IsInRole("Admin"));

        return AccountView(nameof(Login), new LoginForm { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [EnableRateLimiting("account-login")]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination(form.ReturnUrl, User.IsInRole("Admin"));

        if (!ModelState.IsValid)
            return AccountView(nameof(Login), form);

        var normalized = form.UserName.Trim().ToUpperInvariant();
        if (normalized == AdminSetup.UserName.ToUpperInvariant())
        {
            var admin = await database.AdminAccounts.AsNoTracking().SingleOrDefaultAsync(a => a.UserName == AdminSetup.UserName);
            if (admin is not null && PasswordMatches(admin, admin.PasswordHash, form.Password))
            {
                var code = Request.Form["AdminCode"].ToString().Trim();
                var recovery = code.Length == 32 && security.Enabled(admin.Id);
                if (!security.Verify(admin.Id, code))
                {
                    ViewData["NeedCode"] = true;
                    ModelState.AddModelError("", "Nhập mật khẩu và mã xác thực mới hoặc mã dự phòng.");
                    return AccountView(nameof(Login), form);
                }
                await SignIn(admin.UserName, "admin", "Admin", admin.LoginVersion, recovery);
                if (recovery) return RedirectToAction(nameof(Security));
                return SignedInDestination(null, isAdmin: true);
            }
        }
        else
        {
            var customer = await database.CustomerAccounts.AsNoTracking()
                .SingleOrDefaultAsync(account => account.NormalizedUserName == normalized);
            if (customer is not null && customer.PasswordHash.Length > 0 && PasswordMatches(customer, customer.PasswordHash, form.Password))
            {
                await SignIn(customer.UserName, customer.Id.ToString("N"), "Customer", customer.LoginVersion);
                return SignedInDestination(form.ReturnUrl, isAdmin: false);
            }
        }

        ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
        return AccountView(nameof(Login), form);
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl) =>
        User.Identity?.IsAuthenticated == true
            ? SignedInDestination(returnUrl, User.IsInRole("Admin"))
            : AccountView(nameof(Register), new RegisterForm { ReturnUrl = returnUrl });

    [HttpPost]
    [EnableRateLimiting("registration")]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (User.Identity?.IsAuthenticated == true)
            return SignedInDestination(form.ReturnUrl, User.IsInRole("Admin"));

        if (!ModelState.IsValid)
            return AccountView(nameof(Register), form);

        var name = form.UserName.Trim();
        var normalized = name.ToUpperInvariant();
        if (!Regex.IsMatch(name, @"\A[A-Za-z0-9_.-]{3,64}\z"))
            ModelState.AddModelError(nameof(form.UserName), "Tên đăng nhập phải có 3–64 ký tự gồm chữ không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.");
        if (form.Password.Length < 8 || string.IsNullOrWhiteSpace(form.Password))
            ModelState.AddModelError(nameof(form.Password), "Mật khẩu phải có ít nhất 8 ký tự.");
        if (normalized == AdminSetup.UserName.ToUpperInvariant())
            ModelState.AddModelError(nameof(form.UserName), "Tên đăng nhập đã được sử dụng.");
        if (!ModelState.IsValid)
            return AccountView(nameof(Register), form);

        var customer = new CustomerAccount
        {
            UserName = name,
            NormalizedUserName = normalized,
            PhoneNumber = form.PhoneNumber,
            RegistrationBonusPoints = await database.LoyaltySettings
                .Select(rule => rule.RegistrationBonusPoints).SingleAsync(HttpContext.RequestAborted)
        };
        customer.PasswordHash = new PasswordHasher<CustomerAccount>().HashPassword(customer, form.Password);
        database.CustomerAccounts.Add(customer);
        try
        {
            await database.SaveChangesAsync();
        }
        catch (DbUpdateException error) when (
            error.InnerException is SqlException { Number: 2601 or 2627 } ||
            database.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            // Let the unique index arbitrate simultaneous submissions. Do not
            // misreport an unrelated database failure as a duplicate user.
            if (!await database.CustomerAccounts.AsNoTracking().AnyAsync(
                account => account.NormalizedUserName == normalized, HttpContext.RequestAborted))
                throw;
            ModelState.AddModelError(nameof(form.UserName), "Tên đăng nhập đã được sử dụng.");
            return AccountView(nameof(Register), form);
        }

        await SignIn(customer.UserName, customer.Id.ToString("N"), "Customer", customer.LoginVersion);
        return SignedInDestination(form.ReturnUrl, isAdmin: false);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        chat.Disconnect(User.FindFirstValue(ClaimTypes.NameIdentifier)!, User.FindFirstValue("session_id"));
        HttpContext.Session.Remove(ResetSessionKey);
        cart.DismissGuestCart();
        if (User.IsInRole("Admin")) cart.ClearSessionCart();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Menu");
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ChangeAdminPassword() => View(new ChangeAdminPasswordForm());

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [EnableRateLimiting("account-login")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ChangeAdminPassword(ChangeAdminPasswordForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return View(form);

        var userName = User.Identity?.Name;
        var admin = await database.AdminAccounts.AsNoTracking()
            .SingleOrDefaultAsync(account => account.UserName == userName, cancellationToken);
        if (admin == null || !PasswordMatches(admin, admin.PasswordHash, form.CurrentPassword))
        {
            ModelState.AddModelError(nameof(form.CurrentPassword), "Mật khẩu hiện tại không đúng.");
            return View(form);
        }
        if (form.CurrentPassword == form.NewPassword)
        {
            ModelState.AddModelError(nameof(form.NewPassword), "Mật khẩu mới phải khác mật khẩu hiện tại.");
            return View(form);
        }

        var hash = new PasswordHasher<AdminAccount>().HashPassword(admin, form.NewPassword);
        var updated = await database.AdminAccounts
            .Where(account => account.Id == admin.Id && account.LoginVersion == admin.LoginVersion)
            .ExecuteUpdateAsync(update => update
                .SetProperty(account => account.PasswordHash, hash)
                .SetProperty(account => account.LoginVersion, account => account.LoginVersion + 1), cancellationToken);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (updated == 1) chat.Disconnect("admin");
        if (updated == 1)
            TempData["Success"] = "Đã đổi mật khẩu. Vui lòng đăng nhập lại bằng mật khẩu mới.";
        else
            TempData["Error"] = "Phiên đăng nhập đã thay đổi. Vui lòng đăng nhập lại.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Denied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult AccountView(string name, object form) =>
        Request.Headers["X-Account-Dialog"] == "1"
            ? PartialView($"_{name}Form", form)
            : View(name, form);

    private static bool PasswordMatches<TAccount>(TAccount account, string hash, string password)
        where TAccount : class =>
        new PasswordHasher<TAccount>().VerifyHashedPassword(account, hash, password)
            != PasswordVerificationResult.Failed;

    private Task SignIn(string userName, string accountId, string role, long loginVersion = 0, bool recovered = false)
    {
        var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var versionClaim = role == "Admin" ? AdminAccount.LoginVersionClaim : CustomerIdentity.LoginVersionClaim;
        var identity = new ClaimsIdentity(
            [new Claim("session_id", Guid.NewGuid().ToString("N")),
             new Claim("avatar_color", Random.Shared.Next(6).ToString()),
             new Claim(ClaimTypes.Name, userName), new Claim(ClaimTypes.NameIdentifier, accountId),
             new Claim(ClaimTypes.Role, role),
             new Claim(versionClaim, loginVersion.ToString(System.Globalization.CultureInfo.InvariantCulture))], scheme);
        if (recovered) identity.AddClaim(new Claim("recovered", "1"));
        if (role == "Customer") cart.OfferGuestCart(identity.FindFirst("session_id")!.Value);
        HttpContext.Items["AuthenticatedActor"] = userName;
        return HttpContext.SignInAsync(scheme, new ClaimsPrincipal(identity), role == "Admin"
            ? new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(20), AllowRefresh = true }
            : null);
    }

    private IActionResult SignedInDestination(string? returnUrl, bool isAdmin)
    {
        if (isAdmin)
            return RedirectToAction("Index", "Admin");

        return Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl!)
            : RedirectToAction("Index", "Menu");
    }
}
