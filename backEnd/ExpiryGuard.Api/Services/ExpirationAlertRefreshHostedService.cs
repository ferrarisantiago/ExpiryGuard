using ExpiryGuard.Api.Auth;

namespace ExpiryGuard.Api.Services;

public sealed class ExpirationAlertRefreshHostedService(
    IServiceScopeFactory serviceScopeFactory,
    ILogger<ExpirationAlertRefreshHostedService> logger,
    AuthStoreState storeState) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();

        logger.LogInformation("Expiration alert refresh hosted service started.");

        await DelayAndRefreshAsync(TimeSpan.FromSeconds(15), "initial", stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = GetDelayUntilNextRunUtc(DateTime.UtcNow);
            var nextRunUtc = DateTime.UtcNow.Add(delay);

            logger.LogInformation("Next expiration alert refresh scheduled for {NextRunUtc}.", nextRunUtc);

            await DelayAndRefreshAsync(delay, "scheduled", stoppingToken);
        }
    }

    private async Task DelayAndRefreshAsync(TimeSpan delay, string executionKind, CancellationToken stoppingToken)
    {
        try
        {
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, stoppingToken);
            }

            await RefreshAlertsAsync(executionKind, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RefreshAlertsAsync(string executionKind, CancellationToken cancellationToken)
    {
        if (!storeState.DatabaseAvailable)
        {
            logger.LogWarning(
                "Skipping {ExecutionKind} expiration alert refresh because the API is running without the SQL Server database.",
                executionKind);
            return;
        }

        try
        {
            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var batchAlertService = scope.ServiceProvider.GetRequiredService<BatchAlertService>();

            logger.LogInformation("Starting {ExecutionKind} expiration alert refresh.", executionKind);

            var result = await batchAlertService.RefreshAlertsAsync(cancellationToken);

            logger.LogInformation(
                "Completed {ExecutionKind} expiration alert refresh at {ExecutedAtUtc}. Batches={TotalBatchCount}, Created={CreatedCount}, Updated={UpdatedCount}, Removed={RemovedCount}.",
                executionKind,
                result.ExecutedAtUtc,
                result.TotalBatchCount,
                result.CreatedCount,
                result.UpdatedCount,
                result.RemovedCount);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Expiration alert refresh failed during the {ExecutionKind} execution.", executionKind);
        }
    }

    private static TimeSpan GetDelayUntilNextRunUtc(DateTime nowUtc)
    {
        var nextRunUtc = nowUtc.Date.AddDays(1);
        return nextRunUtc - nowUtc;
    }
}
