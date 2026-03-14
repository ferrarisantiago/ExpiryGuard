using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Contracts.Reports;
using ExpiryGuard.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpiryGuard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ReportsController(
    AuthStoreState storeState,
    DashboardReportService dashboardReportService) : ControllerBase
{
    [HttpGet("dashboard-summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> GetDashboardSummary(CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        return Ok(await dashboardReportService.GetDashboardSummaryAsync(cancellationToken));
    }

    [HttpGet("expiring-by-category")]
    public async Task<ActionResult<IReadOnlyList<ExpiringByCategoryResponse>>> GetExpiringByCategory(CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        return Ok(await dashboardReportService.GetExpiringByCategoryAsync(cancellationToken));
    }

    [HttpGet("top-risk-products")]
    public async Task<ActionResult<IReadOnlyList<TopRiskProductResponse>>> GetTopRiskProducts(CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        return Ok(await dashboardReportService.GetTopRiskProductsAsync(cancellationToken));
    }

    private ObjectResult? EnsureDatabaseAvailable()
    {
        if (storeState.DatabaseAvailable)
        {
            return null;
        }

        return StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            message = "Reporting endpoints require the SQL Server database. The API is currently running with in-memory auth fallback only."
        });
    }
}
