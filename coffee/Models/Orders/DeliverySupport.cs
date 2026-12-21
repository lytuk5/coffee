using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CafeDuaHau.Models;

public sealed class DeliveryChange
{
    [Key, ForeignKey(nameof(Order)), MaxLength(32)] public string OrderId { get; set; } = "";
    public Order Order { get; set; } = null!;
    [ConcurrencyCheck] public Guid Revision { get; set; }
    [MaxLength(400)] public string Address { get; set; } = "";
    public int Fee { get; set; }
    public DateTime ScheduledUtc { get; set; }
    public DateTime? AcceptedUtc { get; set; }
}

public sealed class DeliveryClaim
{
    [Key, ForeignKey(nameof(Order)), MaxLength(32)] public string OrderId { get; set; } = "";
    public Order Order { get; set; } = null!;
    [MaxLength(400)] public string Description { get; set; } = "";
    public DateTime SubmittedUtc { get; set; }
    public byte[] Evidence { get; set; } = [];
    [MaxLength(400)] public string? Reply { get; set; }
    public DateTime? RepliedUtc { get; set; }
}
