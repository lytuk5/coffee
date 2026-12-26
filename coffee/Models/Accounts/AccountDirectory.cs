namespace CafeDuaHau.Models;

public sealed class AccountRow
{
    public Guid Id { get; init; }
    public string UserName { get; init; } = "";
    public string? FullName { get; init; }
    public string? PhoneNumber { get; init; }
    public long LoginVersion { get; init; }
    public bool IsLocked { get; init; }
    public string? LockReason { get; init; }
    public DateTime? LockedUntilUtc { get; init; }
    public DateTime? RegisteredAtUtc { get; init; }
    public DateTime? LastLoginUtc { get; init; }
    public int OrderCount { get; init; }
    public long Spending { get; init; }
    public bool Online { get; set; }
}

public sealed record AccountDirectory(IReadOnlyList<AccountRow> Accounts, string? Query, string? State, string? Sort,
    int Page, int Pages, int Total, int Locked, int New, int Matching)
{
    public const int PageSize = 12;
}
