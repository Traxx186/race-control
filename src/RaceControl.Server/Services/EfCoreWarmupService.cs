using Microsoft.EntityFrameworkCore;
using RaceControl.Database;

namespace RaceControl.Server.Services;

public class EfCoreWarmupService(
    ILogger<EfCoreWarmupService> logger,
    RaceControlContext raceControlContext
    ) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            logger.LogInformation("[EF Core Warmup Service] EF Core warmup started");
            await raceControlContext.Sessions
                .OrderBy(s => s.Id)
                .Take(1)
                .AnyAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError("[EF Core Warmup Service] EF Core warmup failed");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}