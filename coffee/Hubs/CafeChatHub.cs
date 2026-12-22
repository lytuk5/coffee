using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Hubs;

public class CafeChatHub(CafeDbContext database) : Hub
{
    private async Task<string> CurrentAdminGroup()
    {
        var version = await database.AdminAccounts.Where(a => a.UserName == CafeDuaHau.Services.AdminSetup.UserName).Select(a => (long?)a.LoginVersion)
            .SingleOrDefaultAsync(Context.ConnectionAborted);
        return $"chat-admins:{version}";
    }
    private bool IsAdmin => Context.User!.IsInRole("Admin");

    private bool IsGuest => Context.User?.Identity?.IsAuthenticated != true;
    private Guid VisitorId => IsGuest
        ? Context.GetHttpContext()?.Items[GuestVisit.ChatKey] is Guid id ? id : throw new HubException("Phiên khách không hợp lệ.")
        : CustomerIdentity.GetId(Context.User!);
    private static string GuestName(Guid id) => $"Khách vãng lai #{id.ToString("N")[..6].ToUpperInvariant()}";

    public override async Task OnConnectedAsync()
    {
        var group = IsAdmin ? $"chat-admins:{Context.User!.FindFirst(AdminAccount.LoginVersionClaim)?.Value}" : (await GetConversationAsync(null)).Group;
        await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }

    [Authorize(Roles = "Admin")]
    public async Task<List<ChatConversation>> GetConversations()
    {
        if (!IsAdmin)
            throw new HubException("Chỉ chủ quán được xem danh sách khách.");

        var latest = database.ChatMessages.GroupBy(message => new { message.CustomerAccountId, message.GuestId })
            .Select(conversation => new
            {
                conversation.Key.CustomerAccountId, conversation.Key.GuestId,
                LastMessageId = conversation.Max(message => message.Id)
            });

        var rows = await (from c in latest
            join customer in database.CustomerAccounts on c.CustomerAccountId equals customer.Id into accounts
            from account in accounts.DefaultIfEmpty()
            orderby c.LastMessageId descending
            select new { c.CustomerAccountId, c.GuestId, Name = account.UserName })
            .ToListAsync(Context.ConnectionAborted);
        return rows.Select(row => row.GuestId is Guid guest
            ? new ChatConversation(guest, GuestName(guest))
            : new ChatConversation(row.CustomerAccountId!.Value, row.Name)).ToList();
    }

    // A new page starts at the current inbox position. Reconnects fetch metadata only.
    public async Task<object> IncomingSince(long? after)
    {
        try
        {
            var query = IncomingMessages();
            if (after == null)
            {
                var latest = await query.MaxAsync(m => (long?)m.Id, Context.ConnectionAborted);
                return new { cursor = latest ?? 0L, entries = Array.Empty<object>() };
            }

            var entries = await query.Where(m => m.Id > after.Value)
                .OrderBy(m => m.Id).Take(100)
                .Select(m => new { m.Id, CustomerAccountId = m.CustomerAccountId ?? m.GuestId })
                .ToListAsync(Context.ConnectionAborted);
            return new { cursor = entries.LastOrDefault()?.Id ?? after.Value, entries };
        }
        catch (OperationCanceledException) when (Context.ConnectionAborted.IsCancellationRequested)
        {
            // The admin left the page during the read. There is no caller left to notify.
            return default!;
        }
    }

    // Reconcile only IDs already marked unread on this device after a disconnect.
    public async Task<List<long>> ExistingIncomingMessages(long[]? ids)
    {
        if (ids is not { Length: > 0 and <= 100 })
            throw new HubException("Chỉ kiểm tra từ 1 đến 100 tin nhắn mỗi lần.");

        return await IncomingMessages().Where(message => ids.Contains(message.Id))
            .Select(message => message.Id).ToListAsync(Context.ConnectionAborted);
    }

    private IQueryable<ChatMessage> IncomingMessages()
    {
        var query = database.ChatMessages.AsNoTracking();
        if (IsAdmin)
            query = query.Where(message => !message.FromAdmin);
        else
        {
            var customer = VisitorId;
            query = query.Where(message => (message.CustomerAccountId ?? message.GuestId) == customer && message.FromAdmin);
        }
        return query;
    }

    public async Task<List<ChatMessage>> GetMessages(Guid? customerId)
    {
        var (conversation, _) = await GetConversationAsync(customerId);
        var recent = await database.ChatMessages.AsNoTracking()
            .Where(message => (message.CustomerAccountId ?? message.GuestId) == conversation)
            .OrderByDescending(message => message.Id)
            .Take(100)
            .ToListAsync(Context.ConnectionAborted);
        recent.Reverse();
        return recent;
    }

    public async Task<ChatMessage> SendMessage(Guid? customerId, string? text)
    {
        var (conversation, group) = await GetConversationAsync(customerId);
        text = text?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 1000)
            throw new HubException("Tin nhắn phải có từ 1 đến 1.000 ký tự.");

        var message = new ChatMessage
        {
            CustomerAccountId = group.StartsWith("chat-guest:") ? null : conversation,
            GuestId = group.StartsWith("chat-guest:") ? conversation : null,
            FromAdmin = IsAdmin,
            Text = text,
            SentAt = DateTimeOffset.UtcNow
        };

        database.ChatMessages.Add(message);
        await database.SaveChangesAsync(Context.ConnectionAborted);
        await Clients.Groups(await CurrentAdminGroup(), group).SendAsync("MessageReceived", message, IsAdmin ? null : IsGuest ? GuestName(conversation) : Context.User?.Identity?.Name);
        return message;
    }

    [Authorize(Roles = "Admin")]
    public async Task<bool> DeleteCustomerMessage(Guid customerId, long messageId)
    {
        var (_, group) = await GetConversationAsync(customerId);
        var deleted = await database.ChatMessages
            .Where(message => message.Id == messageId &&
                (message.CustomerAccountId ?? message.GuestId) == customerId && !message.FromAdmin)
            .ExecuteDeleteAsync(Context.ConnectionAborted);

        if (deleted == 0)
            return false;

        await Clients.Groups(await CurrentAdminGroup(), group)
            .SendAsync("MessageDeleted", customerId, messageId);
        return true;
    }

    private async Task<(Guid Id, string Group)> GetConversationAsync(Guid? customerId)
    {
        var id = IsAdmin
            ? customerId ?? throw new HubException("Hãy chọn khách để trò chuyện.")
            : VisitorId;
        if (!IsAdmin && customerId.HasValue && customerId.Value != id)
            throw new HubException("Bạn chỉ có thể xem cuộc trò chuyện của mình.");

        if (IsGuest || (IsAdmin && await database.ChatMessages.AnyAsync(m => m.GuestId == id, Context.ConnectionAborted)))
            return (id, $"chat-guest:{id:N}");

        var version = await database.CustomerAccounts.Where(customer => customer.Id == id)
            .Select(customer => (long?)customer.LoginVersion).SingleOrDefaultAsync(Context.ConnectionAborted);
        if (version is null)
            throw new HubException("Khách hàng này không còn tồn tại.");

        var versionText = version.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (!IsAdmin && versionText != (Context.User!.FindFirst(CustomerIdentity.LoginVersionClaim)?.Value ?? "0"))
        {
            Context.Abort();
            throw new HubException("Phiên đăng nhập đã hết hiệu lực.");
        }

        return (id, $"chat-customer:{id:N}:{versionText}");
    }
}

public record ChatConversation(Guid CustomerId, string UserName);
