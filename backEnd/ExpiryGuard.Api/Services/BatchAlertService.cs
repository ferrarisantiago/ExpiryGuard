using ExpiryGuard.Api.Contracts.Alerts;
using ExpiryGuard.Api.Data;
using ExpiryGuard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Services;

public sealed class BatchAlertService(ExpiryGuardDbContext dbContext)
{
    public const string Normal = "Normal";
    public const string Warning = "Warning";
    public const string Critical = "Critical";
    public const string Expired = "Expired";

    public AlertResponse CreateAlert(Batch batch, string productName, DateOnly today)
    {
        var alertType = GetAlertType(batch.ExpirationDate, today);
        var createdAt = GetCreatedAt(batch, alertType);

        return new AlertResponse(
            batch.Id,
            batch.Id,
            alertType,
            createdAt,
            productName,
            batch.BatchNumber,
            batch.ExpirationDate,
            batch.ExpirationDate.DayNumber - today.DayNumber,
            batch.Quantity,
            decimal.Round(batch.Quantity * batch.UnitCost, 2, MidpointRounding.AwayFromZero));
    }

    public AlertSummaryResponse CreateSummary(IEnumerable<AlertResponse> alerts)
    {
        var alertList = alerts.ToList();

        return new AlertSummaryResponse(
            alertList.Count,
            alertList.Count(x => x.AlertType == Normal),
            alertList.Count(x => x.AlertType == Warning),
            alertList.Count(x => x.AlertType == Critical),
            alertList.Count(x => x.AlertType == Expired),
            alertList.Sum(x => x.ValueAtRisk),
            alertList.Where(x => x.AlertType is Warning or Critical).Sum(x => x.ValueAtRisk),
            alertList.Where(x => x.AlertType == Expired).Sum(x => x.ValueAtRisk));
    }

    public async Task EnsureAlertsCurrentAsync(CancellationToken cancellationToken)
    {
        var todayUtc = DateTime.UtcNow.Date;

        var alertSnapshot = await dbContext.BatchAlerts
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(group => new
            {
                Count = group.Count(),
                LatestUpdatedAtUtc = group.Max(x => x.UpdatedAtUtc)
            })
            .SingleOrDefaultAsync(cancellationToken);

        var batchCount = await dbContext.Batches.AsNoTracking().CountAsync(cancellationToken);
        var latestBatchUpdatedAtUtc = await dbContext.Batches
            .AsNoTracking()
            .Select(x => (DateTime?)x.UpdatedAtUtc)
            .MaxAsync(cancellationToken);

        var latestAlertUpdatedAtUtc = alertSnapshot?.LatestUpdatedAtUtc;
        var alertCount = alertSnapshot?.Count ?? 0;

        var needsRefresh =
            alertCount != batchCount ||
            latestAlertUpdatedAtUtc is null ||
            latestAlertUpdatedAtUtc.Value.Date < todayUtc ||
            (latestBatchUpdatedAtUtc is not null && latestBatchUpdatedAtUtc > latestAlertUpdatedAtUtc);

        if (needsRefresh)
        {
            await RefreshAlertsAsync(cancellationToken);
        }
    }

    public async Task<AlertRefreshResult> RefreshAlertsAsync(CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc.Date);

        var batches = await dbContext.Batches
            .AsNoTracking()
            .OrderBy(x => x.ExpirationDate)
            .ThenBy(x => x.BatchNumber)
            .Select(x => new
            {
                x.Id,
                x.CreatedAtUtc,
                x.ExpirationDate
            })
            .ToListAsync(cancellationToken);

        var existingAlerts = await dbContext.BatchAlerts.ToListAsync(cancellationToken);
        var alertsByBatchId = existingAlerts.ToDictionary(x => x.BatchId);
        var activeBatchIds = batches.Select(x => x.Id).ToHashSet();

        var removedCount = 0;
        foreach (var staleAlert in existingAlerts.Where(x => !activeBatchIds.Contains(x.BatchId)))
        {
            dbContext.BatchAlerts.Remove(staleAlert);
            removedCount++;
        }

        var createdCount = 0;
        var updatedCount = 0;

        foreach (var batch in batches)
        {
            var nextAlertType = GetAlertType(batch.ExpirationDate, today);

            if (!alertsByBatchId.TryGetValue(batch.Id, out var existingAlert))
            {
                dbContext.BatchAlerts.Add(new BatchAlert
                {
                    Id = Guid.NewGuid(),
                    BatchId = batch.Id,
                    AlertType = nextAlertType,
                    CreatedAtUtc = nowUtc,
                    UpdatedAtUtc = nowUtc
                });
                createdCount++;
                continue;
            }

            var changed = false;

            if (!string.Equals(existingAlert.AlertType, nextAlertType, StringComparison.Ordinal))
            {
                existingAlert.AlertType = nextAlertType;
                existingAlert.CreatedAtUtc = nowUtc;
                changed = true;
            }

            if (existingAlert.UpdatedAtUtc.Date != nowUtc.Date)
            {
                changed = true;
            }

            if (changed)
            {
                existingAlert.UpdatedAtUtc = nowUtc;
                updatedCount++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AlertRefreshResult(batches.Count, createdCount, updatedCount, removedCount, nowUtc);
    }

    public async Task<List<AlertResponse>> LoadAlertsAsync(CancellationToken cancellationToken)
    {
        await EnsureAlertsCurrentAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        return await dbContext.BatchAlerts
            .AsNoTracking()
            .Include(x => x.Batch)
            .ThenInclude(x => x.Product)
            .OrderBy(x => x.Batch.ExpirationDate)
            .ThenBy(x => x.Batch.BatchNumber)
            .Select(x => new AlertResponse(
                x.Id,
                x.BatchId,
                x.AlertType,
                x.CreatedAtUtc,
                x.Batch.Product.Name,
                x.Batch.BatchNumber,
                x.Batch.ExpirationDate,
                x.Batch.ExpirationDate.DayNumber - today.DayNumber,
                x.Batch.Quantity,
                decimal.Round(x.Batch.Quantity * x.Batch.UnitCost, 2, MidpointRounding.AwayFromZero)))
            .ToListAsync(cancellationToken);
    }

    public static string GetAlertType(DateOnly expirationDate, DateOnly today)
    {
        var daysRemaining = expirationDate.DayNumber - today.DayNumber;

        if (daysRemaining < 0)
        {
            return Expired;
        }

        if (daysRemaining <= 7)
        {
            return Critical;
        }

        if (daysRemaining <= 30)
        {
            return Warning;
        }

        return Normal;
    }

    private static DateTime GetCreatedAt(Batch batch, string alertType)
    {
        var thresholdDateUtc = alertType switch
        {
            Expired => batch.ExpirationDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            Critical => batch.ExpirationDate.AddDays(-7).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            Warning => batch.ExpirationDate.AddDays(-30).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            _ => batch.CreatedAtUtc
        };

        return thresholdDateUtc > batch.CreatedAtUtc ? thresholdDateUtc : batch.CreatedAtUtc;
    }
}

public sealed record AlertRefreshResult(
    int TotalBatchCount,
    int CreatedCount,
    int UpdatedCount,
    int RemovedCount,
    DateTime ExecutedAtUtc);
