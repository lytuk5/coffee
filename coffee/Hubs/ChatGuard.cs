using System.Threading.RateLimiting;
using System.Security.Claims;
using CafeDuaHau.Data;
using CafeDuaHau.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Hubs;

public sealed class ChatGuard : IHubFilter, IDisposable
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (string Account, string? Session, Action Abort)> live = new();

    public async Task OnConnectedAsync(HubLifetimeContext connection, Func<HubLifetimeContext, Task> next)
    {
        var context = connection.Context;
        live[context.ConnectionId] = (context.UserIdentifier ?? "guest:" + context.ConnectionId, context.User?.FindFirstValue("session_id"), context.Abort);
        try { await next(connection); }
        catch (OperationCanceledException) when (context.ConnectionAborted.IsCancellationRequested)
        {
            live.TryRemove(context.ConnectionId, out _);
        }
        catch { live.TryRemove(context.ConnectionId, out _); throw; }
    }

    public Task OnDisconnectedAsync(HubLifetimeContext connection, Exception? error,
        Func<HubLifetimeContext, Exception?, Task> next)
    {
        live.TryRemove(connection.Context.ConnectionId, out _);
        return next(connection, error);
    }

    public bool IsOnline(string account) => live.Values.Any(connection => connection.Account == account);

    public void Disconnect(string account, string? session = null)
    {
        foreach (var connection in live.Values)
            if (connection.Account == account && (session == null || connection.Session == session))
                connection.Abort();
    }

    private readonly PartitionedRateLimiter<string> messages = PartitionedRateLimiter.Create<string, string>(id =>
        RateLimitPartition.GetFixedWindowLimiter(id, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30, Window = TimeSpan.FromMinutes(1)
        }));

    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext call,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        var user = call.Context.User!;
        if (user.Identity?.IsAuthenticated != true)
        {
            var http = call.Context.GetHttpContext();
            if (http?.Items[CafeDuaHau.Services.GuestVisit.ChatKey] is not Guid)
                throw new HubException("Phiên khách đã hết hạn.");
            if (call.HubMethodName == nameof(CafeChatHub.SendMessage))
            {
                using var permit = messages.AttemptAcquire("guest:" + http.Connection.RemoteIpAddress);
                if (!permit.IsAcquired) throw new HubException("Bạn gửi quá nhanh. Hãy thử lại sau một phút.");
            }
            return await next(call);
        }
        var db = call.ServiceProvider.GetRequiredService<CafeDbContext>();
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var admin = user.IsInRole("Admin");
        var customerId = admin ? Guid.Empty : Guid.Parse(id);
        long? version = admin
            ? await db.AdminAccounts.Where(a => a.UserName == CafeDuaHau.Services.AdminSetup.UserName).Select(a => (long?)a.LoginVersion).SingleOrDefaultAsync()
            : await db.CustomerAccounts.Where(c => c.Id == customerId && (!c.IsLocked || c.LockedUntilUtc <= DateTime.UtcNow)).Select(c => (long?)c.LoginVersion).SingleOrDefaultAsync();
        if (version == null || user.FindFirstValue(admin ? AdminAccount.LoginVersionClaim :
                CafeDuaHau.Services.CustomerIdentity.LoginVersionClaim) != version.Value.ToString(System.Globalization.CultureInfo.InvariantCulture))
        {
            call.Context.Abort();
            throw new HubException("Phiên đã hết hiệu lực.");
        }
        if (call.HubMethodName == nameof(CafeChatHub.SendMessage))
        {
            using var lease = messages.AttemptAcquire(id);
            if (!lease.IsAcquired) throw new HubException("Bạn gửi quá nhanh. Hãy thử lại sau một phút.");
        }
        try { return await next(call); }
        catch (OperationCanceledException) when (call.Context.ConnectionAborted.IsCancellationRequested &&
            call.HubMethodName is nameof(CafeChatHub.GetConversations) or nameof(CafeChatHub.GetMessages)
                or nameof(CafeChatHub.ExistingIncomingMessages) or nameof(CafeChatHub.IncomingSince))
        {
            // The caller disconnected during a read. Never swallow failed writes or timeouts on live connections.
            return null;
        }
    }

    public void Dispose() => messages.Dispose();
}
