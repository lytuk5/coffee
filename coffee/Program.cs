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
            if (context.Principal?.IsInRole("Admin") == true)
                context.ShouldRenew = context.Request.RouteValues["controller"] != null &&
                    context.Request.RouteValues["action"]?.ToString() is not ("PaymentStatus" or "PaymentStatuses");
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

            var version = Guid.TryParseExact(principal.FindFirstValue(ClaimTypes.NameIdentifier), "N", out var id)
                ? await database.CustomerAccounts.Where(customer => customer.Id == id)
                    .Select(customer => (long?)customer.LoginVersion)
                    .SingleOrDefaultAsync(context.HttpContext.RequestAborted)
                : null;
            if (version?.ToString(CultureInfo.InvariantCulture) !=
                (principal.FindFirstValue(CustomerIdentity.LoginVersionClaim) ?? "0"))
                context.RejectPrincipal();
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
    foreach (var (name, limit) in new[] { ("registration", 5), ("checkout", 20) })
        options.AddPolicy(name, context =>
            RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit, Window = TimeSpan.FromMinutes(1)
            }));
    options.AddPolicy("account-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1)
        }));
    options.AddPolicy("password-reset-send", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(5)
        }));
    options.AddPolicy("password-reset-check", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(5)
        }));
});
builder.Services.AddSingleton<ChatGuard>();
builder.Services.AddSignalR(o => o.AddFilter<ChatGuard>());
builder.Services.AddScoped<AccountSecurity>();

builder.Services.AddControllersWithViews(options =>
{
    // Tự động kiểm tra anti-forgery token cho mọi request POST
    options.Filters.Add<AuditFilter>();
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddHttpContextAccessor();

// Giỏ hàng lưu trong Session (bộ nhớ của máy chủ)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = sessionCookieName;
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(8);
});

builder.Services.AddSingleton(builder.Configuration.GetSection("BankTransfer").Get<BankTransfer>() ?? new BankTransfer());
builder.Services.AddScoped<CartService>();
builder.Services.AddDbContext<CafeDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("CafeDatabase")));
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddHostedService<TransferExpiry>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<CafeDbContext>();
    database.Database.Migrate();
    if (setupAdmin)
    {
        Environment.ExitCode = AdminSetup.Run(database);
        return;
    }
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

app.UseStaticFiles(new StaticFileOptions
{
    // Tắt cache khi phát triển để luôn thấy bản CSS/JS/ảnh mới nhất
    OnPrepareResponse = ctx =>
    {
        if (app.Environment.IsDevelopment())
        {
            ctx.Context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
        }
    }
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
// Session commits on the way out, so keep it inside the lock for cart requests.
var cartLocks = Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
app.Use(async (context, next) =>
{
    if (context.GetRouteValue("controller") is not ("Cart" or "Orders" or "Account") ||
        !context.Request.Cookies.TryGetValue(sessionCookieName, out var sessionCookie))
    {
        await next(context);
        return;
    }

    var gate = cartLocks[(uint)StringComparer.Ordinal.GetHashCode(sessionCookie) % (uint)cartLocks.Length];
    await gate.WaitAsync(context.RequestAborted);
    try { await next(context); }
    finally { gate.Release(); }
});
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<CafeChatHub>("/cafe-chat", options => options.CloseOnAuthenticationExpiration = true);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Menu}/{action=Index}/{id?}");

app.Run();
