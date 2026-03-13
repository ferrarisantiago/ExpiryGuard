using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Contracts.Alerts;
using ExpiryGuard.Api.Data;
using ExpiryGuard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class AlertsController(
    ExpiryGuardDbContext dbContext,
    AuthStoreState storeState,
    BatchAlertService batchAlertService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AlertResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var alerts = await LoadAlertsAsync(cancellationToken);
        return Ok(alerts);
    }

    [HttpGet("expiring-soon")]
    public async Task<ActionResult<IReadOnlyList<AlertResponse>>> GetExpiringSoon(CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var alerts = await LoadAlertsAsync(cancellationToken);

        return Ok(alerts
            .Where(x => x.AlertType is BatchAlertService.Warning or BatchAlertService.Critical)
            .ToList());
    }

    [HttpGet("expired")]
    public async Task<ActionResult<IReadOnlyList<AlertResponse>>> GetExpired(CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var alerts = await LoadAlertsAsync(cancellationToken);
        return Ok(alerts.Where(x => x.AlertType == BatchAlertService.Expired).ToList());
    }

    [HttpGet("summary")]
    public async Task<ActionResult<AlertSummaryResponse>> GetSummary(CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var alerts = await LoadAlertsAsync(cancellationToken);
        return Ok(batchAlertService.CreateSummary(alerts));
    }

    private async Task<List<AlertResponse>> LoadAlertsAsync(CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);

        var batches = await dbContext.Batches
            .AsNoTracking()
            .Include(x => x.Product)
            .OrderBy(x => x.ExpirationDate)
            .ThenBy(x => x.BatchNumber)
            .ToListAsync(cancellationToken);

        return batches
            .Select(x => batchAlertService.CreateAlert(x, x.Product.Name, today))
            .ToList();
    }

    private ObjectResult? EnsureDatabaseAvailable()
    {
        if (storeState.DatabaseAvailable)
        {
            return null;
        }

        return StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            message = "Inventory endpoints require the SQL Server database. The API is currently running with in-memory auth fallback only."
        });
    }
}
