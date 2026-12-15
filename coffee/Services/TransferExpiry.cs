namespace CafeDuaHau.Services;

public sealed class TransferExpiry(IServiceScopeFactory scopes, ILogger<TransferExpiry> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var orders = scope.ServiceProvider.GetRequiredService<OrderRepository>();
                foreach (var id in orders.ExpiredIds())
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    try
                    {
                        if (orders.Expire(id) == OrderStatusUpdateResult.StockLimitExceeded)
                            log.LogError("Cannot release stock for expired order {OrderId}", id);
                    }
                    catch (Exception error) { log.LogError(error, "Cannot expire {OrderId}", id); }
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogError(error, "Cannot scan expired orders");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}