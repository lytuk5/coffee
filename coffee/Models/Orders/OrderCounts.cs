namespace CafeDuaHau.Models;

public sealed record OrderCounts(int All, int Pending, int Waiting, int Delivered,
    int PendingWithCancellation, int Cancellations);
