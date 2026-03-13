using ExpiryGuard.Api.Contracts.Alerts;
using ExpiryGuard.Api.Models;

namespace ExpiryGuard.Api.Services;

public sealed class BatchAlertService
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

    private static string GetAlertType(DateOnly expirationDate, DateOnly today)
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
