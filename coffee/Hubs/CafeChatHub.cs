using CafeDuaHau.Data;
using CafeDuaHau.Models;
using CafeDuaHau.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CafeDuaHau.Hubs;

[Authorize(Roles = "Admin,Customer")]
public class CafeChatHub(CafeDbContext database) : Hub
{
    private async Task<string> CurrentAdminGroup()
    {
        var version = await database.AdminAccounts.Where(a => a.UserName == CafeDuaHau.Services.AdminSetup.UserName).Select(a => (long?)a.LoginVersion)
            .SingleOrDefaultAsync(Context.ConnectionAborted);
        return $"chat-admins:{version}";
    }
    private bool IsAdmin => Context.User!.IsInRole("Admin");

    public override async Task OnConnectedAsync()
    {
        var group = IsAdmin ? $"chat-admins:{Context.User!.FindFirst(AdminAccount.LoginVersionClaim)?.Value}" : (await GetConversationAsync(null)).Group;
        await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }

    public async Task<List<ChatConversation>> GetConversations()
    {
        if (!IsAdmin)
            throw new HubException("Chỉ chủ quán được xem danh sách khách.");

        var latest = database.ChatMessages.GroupBy(message => message.CustomerAccountId)
            .Select(conversation => new
            {
                CustomerId = conversation.Key,
                LastMessageId = conversation.Max(message => message.Id)
            });

        return await (
            from conversation in latest
            join customer in database.CustomerAccounts on conversation.CustomerId equals customer.Id
            orderby conversation.LastMessageId descending
            select new ChatConversation(customer.Id, customer.UserName))
            .ToListAsync(Context.ConnectionAborted);
    }

    public async Task<List<ChatMessage>> GetMessages(Guid? customerId)
    {
        var (conversation, _) = await GetConversationAsync(customerId);
        var recent = await database.ChatMessages.AsNoTracking()
            .Where(message => message.CustomerAccountId == conversation)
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
            CustomerAccountId = conversation,
            FromAdmin = IsAdmin,
            Text = text,
            SentAt = DateTimeOffset.UtcNow
        };

        database.ChatMessages.Add(message);
        await database.SaveChangesAsync(Context.ConnectionAborted);
        await Clients.Groups(await CurrentAdminGroup(), group).SendAsync("MessageReceived", message, IsAdmin ? null : Context.User?.Identity?.Name);
        return message;
    }

    [Authorize(Roles = "Admin")]
    public async Task<bool> DeleteCustomerMessage(Guid customerId, long messageId)
    {
        var deleted = await database.ChatMessages
            .Where(message => message.Id == messageId &&
                message.CustomerAccountId == customerId && !message.FromAdmin)
            .ExecuteDeleteAsync(Context.ConnectionAborted);

        if (deleted == 0)
            return false;

        var (_, group) = await GetConversationAsync(customerId);
        await Clients.Groups(await CurrentAdminGroup(), group)
            .SendAsync("MessageDeleted", customerId, messageId);
        return true;
    }

    private async Task<(Guid Id, string Group)> GetConversationAsync(Guid? customerId)
    {
        var id = IsAdmin
            ? customerId ?? throw new HubException("Hãy chọn khách để trò chuyện.")
            : CustomerIdentity.GetId(Context.User!);
        if (!IsAdmin && customerId.HasValue && customerId.Value != id)
            throw new HubException("Bạn chỉ có thể xem cuộc trò chuyện của mình.");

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
