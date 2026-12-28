using Library.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.BackgroundJobs;

/// <summary>Runs overdue detection once per library-local day at 08:00.</summary>
public sealed class OverdueProcessingJob(IServiceScopeFactory scopeFactory, IClock clock,
    ILogger<OverdueProcessingJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateOnly? completedDate = null;
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = TimeZoneInfo.ConvertTime(clock.UtcNow, clock.LibraryTimeZone);
            var today = DateOnly.FromDateTime(now);
            var dueNow = now.TimeOfDay >= TimeSpan.FromHours(8) && completedDate != today;
            var next = now.Date.AddHours(8);
            if (next <= now) next = next.AddDays(1);
            var delay = dueNow ? TimeSpan.Zero : next - now;
            try
            {
                await Task.Delay(delay, stoppingToken);
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IOverdueProcessingService>().ProcessAsync(stoppingToken);
                completedDate = today;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Daily overdue processing job failed.");
                try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            }
        }
    }
}
