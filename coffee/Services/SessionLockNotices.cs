using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CafeDuaHau.Services;

// Scoped to the request. Only cookie validation can capture a newly revoked login.
public sealed class SessionLockNotices(CafeDbContext database, IMemoryCache cache)
{
    private const string TabKey = "customer:lock-notice";
    private sealed record Revocation(Guid CustomerId, long Version, string Scope);
    private Revocation? revocation;
    private LockedSession? current;

    public void Capture(Guid id, long version, LockedSession locked)
    {
        revocation = new(id, version, locked.Scope);
        current = locked;
    }

    public async Task<LockedSession?> ForNavigationAsync(HttpContext http)
    {
        if (current == null || revocation == null) return null;
        // Keep a short-lived reference for tabs sharing this browser session. The public
        // view scope alone must never grant access to a customer's lock reason.
        var handle = Guid.NewGuid().ToString("N");
        cache.Set((TabKey, handle), revocation, TimeSpan.FromMinutes(1));
        http.Session.SetString(TabKey, handle);
        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return current;
    }

    public async Task<LockedSession?> ForTabAsync(HttpContext http, string? scope)
    {
        if (scope is not { Length: 64 } || http.User.Identity?.IsAuthenticated == true) return null;
        if (current != null)
            return current.Scope == scope ? await ForNavigationAsync(http) : null;

        // Another tab has already cleared the auth cookie. Recheck the same lock
        // so an unlock, expiry or a subsequent lock cannot replay a stale notice.
        var handle = http.Session.GetString(TabKey);
        if (handle == null || !cache.TryGetValue((TabKey, handle), out Revocation? prior) ||
            prior == null || prior.Scope != scope) return null;

        var now = DateTime.UtcNow;
        var account = await database.CustomerAccounts.AsNoTracking()
            .Where(c => c.Id == prior.CustomerId && c.LoginVersion == prior.Version &&
                        c.IsLocked && (c.LockedUntilUtc == null || c.LockedUntilUtc > now))
            .Select(c => new { c.LockReason, c.LockedUntilUtc })
            .SingleOrDefaultAsync(http.RequestAborted);
        return account == null ? null :
            new LockedSession(scope, LoginLockNotice.Create(account.LockReason, account.LockedUntilUtc));
    }
}
