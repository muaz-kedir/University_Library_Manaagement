using Library.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Library.Infrastructure.BackgroundJobs;

/// <summary>Runs overdue detection once per library-local day at the configured hour (default 08:00 EAT) with bounded backoff.</summary>
public sealed class OverdueProcessingJob(
    IServiceScopeFactory scopeFactory,
    IClock clock,
    IOptions<BackgroundJobsOptions> options,
    ILogger<OverdueProcessingJob> logger) : BackgroundService
{
    private readonly SemaphoreSlim _executionLock = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogInformation("OverdueProcessingJob is disabled by configuration.");
            return;
        }

        var runHour = Math.Clamp(settings.OverdueRunHourLocal, 0, 23);
        var maxFailures = Math.Max(1, settings.MaxConsecutiveFailures);
        var baseBackoff = TimeSpan.FromMinutes(Math.Max(1, settings.RetryBackoffMinutes));
        DateOnly? completedDate = null;

        while (!stoppingToken.IsCancellationRequested)
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(clock.UtcNow, clock.LibraryTimeZone);
            var today = DateOnly.FromDateTime(localNow);
            var scheduledToday = localNow.Date.AddHours(runHour);
            var dueNow = localNow >= scheduledToday && completedDate != today && (settings.RunOnStartup || completedDate.HasValue);

            var delay = dueNow
                ? TimeSpan.Zero
                : (localNow < scheduledToday ? scheduledToday : scheduledToday.AddDays(1)) - localNow;

            try
            {
                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, stoppingToken);

                var executedDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(clock.UtcNow, clock.LibraryTimeZone));
                await RunDayPassAsync(maxFailures, baseBackoff, stoppingToken);
                // Mark the day completed even if max retries were exhausted so we do not loop indefinitely every minute.
                completedDate = executedDate;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }

    internal async Task RunDayPassAsync(int maxFailures, TimeSpan baseBackoff, CancellationToken stoppingToken)
    {
        if (!await _executionLock.WaitAsync(0, stoppingToken))
        {
            logger.LogWarning("Skipping OverdueProcessingJob pass because a previous pass is still running.");
            return;
        }

        try
        {
            for (var failure = 0; failure < maxFailures; failure++)
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IOverdueProcessingService>().ProcessAsync(stoppingToken);
                    return;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Daily overdue processing job failed (attempt {Attempt}/{MaxAttempts}).", failure + 1, maxFailures);
                    if (failure + 1 >= maxFailures)
                    {
                        logger.LogError("OverdueProcessingJob reached maximum consecutive failures ({MaxAttempts}); deferring until next daily window.", maxFailures);
                        return;
                    }

                    var delay = TimeSpan.FromTicks(Math.Min(baseBackoff.Ticks * (failure + 1), TimeSpan.FromHours(1).Ticks));
                    await Task.Delay(delay, stoppingToken);
                }
            }
        }
        finally
        {
            _executionLock.Release();
        }
    }
}
