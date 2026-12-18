namespace CafeDuaHau.Models;

public record MenuReviewEntry(Guid CustomerAccountId, string UserName, int Rating, string Comment, DateTime CreatedAt);
