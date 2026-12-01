using Microsoft.Extensions.Caching.Memory;

namespace CafeDuaHau.Services;

public sealed class PasswordResetRequests : IDisposable
{
    private readonly MemoryCache requests = new(new MemoryCacheOptions { SizeLimit = 500 });
    private readonly MemoryCache sends = new(new MemoryCacheOptions { SizeLimit = 10_000 });
    private readonly object gate = new();
    private DateTimeOffset unavailableUntil;

    public bool SmsUnavailable
    {
        get { lock (gate) return unavailableUntil > DateTimeOffset.UtcNow; }
    }

    public void MarkSmsUnavailable()
    {
        lock (gate)
            unavailableUntil = DateTimeOffset.UtcNow.AddMinutes(1);
    }

    public bool TryReserveSend(string phone)
    {
        lock (gate)
        {
            var now = DateTimeOffset.UtcNow;
            var recent = sends.Get<List<DateTimeOffset>>(phone) ?? [];
            recent.RemoveAll(sent => sent <= now.AddMinutes(-15));
            if (recent.Count >= 3 || (recent.Count > 0 && recent[^1] > now.AddMinutes(-1)))
                return false;

            recent.Add(now);
            sends.Set(phone, recent, new MemoryCacheEntryOptions
            {
                Size = 1,
                AbsoluteExpiration = now.AddMinutes(15)
            });
            return sends.TryGetValue(phone, out _);
        }
    }

    public sealed record Request(Guid Id, Guid CustomerId, string PhoneNumber, string PasswordHash, string VerificationSid);

    public Request? Get(Guid id)
    {
        lock (gate)
            return requests.Get<Request>(id);
    }

    public void Add(Request request)
    {
        lock (gate)
            requests.Set(request.Id, request, new MemoryCacheEntryOptions
            {
                Size = 1,
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
            });
    }

    public void Remove(Guid id)
    {
        lock (gate)
            requests.Remove(id);
    }

    public void Dispose()
    {
        requests.Dispose();
        sends.Dispose();
    }
}
