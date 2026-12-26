using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using CafeDuaHau.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authentication.Cookies;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.EntityFrameworkCore;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Globalization;

var setupAdmin = args is ["--setup-admin"];
var builder = WebApplication.CreateBuilder(setupAdmin ? [] : args);
var requireTls = !builder.Environment.IsDevelopment();
builder.Services.Configure<CookiePolicyOptions>(o =>
{
    o.Secure = requireTls ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
    o.HttpOnly = Microsoft.AspNetCore.CookiePolicy.HttpOnlyPolicy.Always;
});
builder.Services.AddHsts(o => { o.MaxAge = TimeSpan.FromDays(180); });
var demo = builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("BankTransfer:Demo");
var cookiePrefix = demo ? ".DuaHau.Demo" : ".DuaHau";
var sessionCookieName = cookiePrefix + ".Session";
if (demo)
{
    builder.Services.AddDataProtection().SetApplicationName("CafeDuaHau.WebDemo");
    builder.Services.AddAntiforgery(options => options.Cookie.Name = cookiePrefix + ".Antiforgery");
    builder.Services.Configure<CookieTempDataProviderOptions>(options => options.Cookie.Name = cookiePrefix + ".TempData");
}

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.HttpOnly = true;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Denied";
        options.Cookie.Name = cookiePrefix + ".Account";
        options.Events.OnCheckSlidingExpiration = context =>
        {
            if (context.Request.RouteValues["action"]?.ToString() == "ViewScope")
                context.ShouldRenew = false;
            if (context.Principal?.IsInRole("Admin") == true)
            {
                // Respect the framework's half-life threshold. Background refreshes
                // must never extend the lifetime of an unattended admin session.
                var request = context.Request;
                context.ShouldRenew &= request.RouteValues["controller"] != null &&
                    request.RouteValues["action"]?.ToString() is not
                        ("PaymentStatus" or "PaymentStatuses" or "Latest" or "Stages" or
                         "Availability" or "Summary" or "ViewScope" or "Shipping" or "Estimate") &&
                    !(request.RouteValues["action"]?.ToString() == "Checkout" &&
                      request.Headers["X-Checkout-Refresh"] == "1") &&
                    (!HttpMethods.IsGet(request.Method) ||
                     !request.Headers.TryGetValue("Sec-Fetch-Mode", out var mode) || mode == "navigate");
            }
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            if (context.Principal is not { } principal)
                return;

            var database = context.HttpContext.RequestServices.GetRequiredService<CafeDbContext>();
            if (principal.IsInRole("Admin"))
            {
                var userName = principal.Identity?.Name;
                var adminVersion = await database.AdminAccounts.Where(admin => admin.UserName == userName)
                    .Select(admin => (long?)admin.LoginVersion).SingleOrDefaultAsync(context.HttpContext.RequestAborted);
                if (adminVersion?.ToString(CultureInfo.InvariantCulture) !=
                    (principal.FindFirstValue(AdminAccount.LoginVersionClaim) ?? "0"))
                    context.RejectPrincipal();
                return;
            }

            if (!principal.IsInRole("Customer"))
                return;

            var now = DateTime.UtcNow;
            var account = Guid.TryParseExact(principal.FindFirstValue(ClaimTypes.NameIdentifier), "N", out var id)
                ? await database.CustomerAccounts.Where(customer => customer.Id == id)
                    .Select(customer => new
                    {
                        customer.LoginVersion,
                        customer.IsLocked,
                        customer.LockedUntilUtc,
                        customer.LockReason,
                        PendingBonus = customer.RegistrationBonusNotified ? 0 : customer.RegistrationBonusPoints
                    })
                    .SingleOrDefaultAsync(context.HttpContext.RequestAborted)
                : null;
            var version = principal.FindFirstValue(CustomerIdentity.LoginVersionClaim) ?? "0";
            if (account is { IsLocked: true } && (account.LockedUntilUtc == null || account.LockedUntilUtc > now))
            {
                context.RejectPrincipal();
                // A lock increments LoginVersion. Only the session it just revoked may see the reason.
                if (account.LoginVersion > 0 &&
                    (account.LoginVersion - 1).ToString(CultureInfo.InvariantCulture) == version &&
                    principal.HasClaim(c => c.Type == "session_id"))
                {
                    context.HttpContext.RequestServices.GetRequiredService<SessionLockNotices>()
                        .Capture(id, account.LoginVersion, new LockedSession(CustomerIdentity.ViewScope(principal),
                            LoginLockNotice.Create(account.LockReason, account.LockedUntilUtc)));
                }
            }
            else if (account?.LoginVersion.ToString(CultureInfo.InvariantCulture) != version)
                context.RejectPrincipal();
            else if (account is { PendingBonus: > 0 })
                context.HttpContext.Items[CustomerIdentity.PendingBonusKey] = account.PendingBonus;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddSingleton<PasswordResetRequests>();
builder.Services.AddHttpClient<PasswordResetSms>(client => client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        var response = context.HttpContext.Response;
        response.ContentType = "text/plain; charset=utf-8";
        await response.WriteAsync("Bạn đã gửi quá nhiều yêu cầu. Vui lòng đợi vài phút rồi thử lại.", cancellationToken);
    };
    foreach (var (name, limit, minutes) in new[]
    {
        ("registration", 5, 1),
        ("order-lookup", 6, 1),
        ("checkout", 20, 1),
        ("shipping", 30, 1),
        ("bank-webhook", 120, 1),
        ("account-login", 10, 1),
        ("password-reset-send", 5, 5),
        ("password-reset-check", 5, 5)
    })
    {
        options.AddPolicy(name, context =>
            RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit, Window = TimeSpan.FromMinutes(minutes)
            }));
    }
});
builder.Services.AddSingleton<ChatGuard>();
builder.Services.AddSignalR(o => o.AddFilter<ChatGuard>());
builder.Services.AddScoped<AccountSecurity>();
builder.Services.AddScoped<SessionLockNotices>();

builder.Services.AddControllersWithViews(options =>
{
    // Tự động kiểm tra anti-forgery token cho mọi request POST
    options.Filters.Add<AuditFilter>();
    options.Filters.Add<CartConflictFilter>();
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddHttpContextAccessor();

// Session giữ giỏ khách vãng lai và quản trị viên.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = sessionCookieName;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(8);
});

builder.Services.AddSingleton(builder.Configuration.GetSection("BankTransfer").Get<BankTransfer>() ?? new BankTransfer());
builder.Services.AddScoped<CartService>();
if (builder.Configuration["Delivery:Provider"] is string deliveryProvider &&
    !new[] { "GrabMaps", "Geoapify" }.Contains(deliveryProvider, StringComparer.OrdinalIgnoreCase))
    throw new InvalidOperationException("Invalid Delivery:Provider.");
builder.Services.AddSingleton<Geoapify>();
builder.Services.AddHttpClient(nameof(Geoapify), client => client.Timeout = TimeSpan.FromSeconds(7))
    .RemoveAllLoggers()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<GrabMaps>();
builder.Services.AddHttpClient(nameof(GrabMaps), client => client.Timeout = TimeSpan.FromSeconds(6))
    .RemoveAllLoggers()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<AddressLookup>();
builder.Services.AddSingleton<DeliveryRoutes>();
builder.Services.AddDbContext<CafeDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CafeDatabase")));
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddHostedService<TransferExpiry>();

var app = builder.Build();

if (setupAdmin)
{
    using var scope = app.Services.CreateScope();
    var database = scope.ServiceProvider.GetRequiredService<CafeDbContext>();
    Environment.ExitCode = AdminSetup.Run(database);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
    // Fail closed even if Kestrel has no HTTPS redirect port.
    app.Use(async (context, next) =>
    {
        if (!context.Request.IsHttps) { context.Response.StatusCode = 400; return; }
        await next();
    });
}

app.UseCookiePolicy();
app.UseMiddleware<SecurityHeaders>();
app.UseStatusCodePagesWithReExecute("/Home/Error{0}");
app.Use(async (context, next) =>
{
    await next();
    if (context.Response.StatusCode != 404 && context.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodePagesFeature>() is { } pages)
        pages.Enabled = false;
});

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx => SecurityHeaders.PrepareAsset(ctx.Context)
});

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/cafe-chat") &&
        context.Request.Headers.Origin.Count > 0 &&
        !string.Equals(context.Request.Headers.Origin.ToString(),
            $"{context.Request.Scheme}://{context.Request.Host}", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    await next(context);
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
// Session commits on the way out, so keep it inside the lock for cart requests.
var cartLocks = Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
app.Use(async (context, next) =>
{
    var cartOwner = context.User.IsInRole("Customer")
        ? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
        : context.Request.Cookies[sessionCookieName];
    if (cartOwner == null || context.GetRouteValue("controller") is not ("Cart" or "Orders" or "Account"))
    {
        await next(context);
        return;
    }

    var gate = cartLocks[(uint)StringComparer.Ordinal.GetHashCode(cartOwner) % (uint)cartLocks.Length];
    await gate.WaitAsync(context.RequestAborted);
    try { await next(context); }
    finally { gate.Release(); }
});
app.UseSession();
app.UseMiddleware<GuestVisit>();
app.UseAuthorization();

app.MapHub<CafeChatHub>("/cafe-chat", options => options.CloseOnAuthenticationExpiration = true);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Menu}/{action=Index}/{id?}");

app.Run();
