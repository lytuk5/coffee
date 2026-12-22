namespace CafeDuaHau.Models;

public class ChatMessage
{
    public long Id { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid? CustomerAccountId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid? GuestId { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("customerAccountId")]
    public Guid ConversationId => (CustomerAccountId ?? GuestId)!.Value;
    public bool FromAdmin { get; set; }
    public string Text { get; set; } = "";
    public DateTimeOffset SentAt { get; set; }
}
