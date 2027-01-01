using Library.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Library.Infrastructure.BackgroundJobs;

/// <summary>Runs the approved hourly hold-expiry workflow (BR-19, BR-35) with non-overlap and bounded backoff.</summary>
public sealed class ReservationExpiryJob(
    IServiceScopeFactory scopeFactory,
    IOptions<BackgroundJobsOptions> options,
    ILogger<ReservationExpiryJob> logger) : BackgroundService
{
    private readonly SemaphoreSlim _executionLock = new(1, 1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogInformation("ReservationExpiryJob is disabled by configuration.");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, settings.ExpiryIntervalMinutes));
        var maxFailures = Math.Max(1, settings.MaxConsecutiveFailures);
        var baseBackoff = TimeSpan.FromMinutes(Math.Max(1, settings.RetryBackoffMinutes));

        try
        {
            if (settings.RunOnStartup)
                await RunPassAsync(maxFailures, baseBackoff, stoppingToken);

            using var timer = new PeriodicTimer(interval);
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunPassAsync(maxFailures, baseBackoff, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal graceful shutdown.
        }
    }

    internal async Task RunPassAsync(int maxFailures, TimeSpan baseBackoff, CancellationToken stoppingToken)
    {
        if (!await _executionLock.WaitAsync(0, stoppingToken))
        {
            logger.LogWarning("Skipping ReservationExpiryJob pass because a previous pass is still running.");
            return;
        }

        try
        {
            for (var failure = 0; failure < maxFailures; failure++)
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IReservationService>().ExpireDueAsync(stoppingToken);
                    return;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Reservation expiry job failed (attempt {Attempt}/{MaxAttempts}).", failure + 1, maxFailures);
                    if (failure + 1 >= maxFailures)
                    {
                        logger.LogError("ReservationExpiryJob reached maximum consecutive failures ({MaxAttempts}); waiting until next scheduled interval.", maxFailures);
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
