using System.ComponentModel.DataAnnotations;

namespace CafeDuaHau.Models;

public class CustomerCart
{
    [Key] public Guid CustomerId { get; set; }
    public string ItemsJson { get; set; } = "[]";
    [ConcurrencyCheck] public Guid Revision { get; set; } = Guid.NewGuid();
}
