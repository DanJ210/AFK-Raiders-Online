using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Realtime;

public sealed class PrivateEventRetentionClock(
    RaidCoordinator raids,
    TimeProvider time) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        raids.CleanupPrivateEventRetention();
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            raids.CleanupPrivateEventRetention();
    }
}
