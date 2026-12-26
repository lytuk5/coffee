namespace CafeDuaHau.Models;

public partial class ChatMessage
{
    [System.Text.Json.Serialization.JsonPropertyName("customerAccountId")]
    public Guid ConversationId => (CustomerAccountId ?? GuestId)!.Value;
}
