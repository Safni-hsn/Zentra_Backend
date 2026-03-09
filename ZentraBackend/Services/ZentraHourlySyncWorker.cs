using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace ZentraBackend.Services;

public class ZentraHourlySyncWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public ZentraHourlySyncWorker(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            using var scope = _scopeFactory.CreateScope();
            var sync = scope.ServiceProvider.GetRequiredService<ZentraSyncService>();

            var deviceSn = "z6-22839";

            // pull last 2 days (safe window) but MRID makes it incremental
            var end = DateTimeOffset.Now;
var start = end.AddHours(-1);

            await sync.SyncIncrementalAsync(deviceSn, start, end, stoppingToken);

            // wait 1 hour
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}