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
    DashboardReportService dashboardReportService,
    AdvancedReportService advancedReportService,
    CsvExportService csvExportService) : ControllerBase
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

    [HttpGet("expiring-soon")]
    public async Task<ActionResult<IReadOnlyList<ExpiringSoonReportRowResponse>>> GetExpiringSoon(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        return Ok(await advancedReportService.GetExpiringSoonReportAsync(filters, cancellationToken));
    }

    [HttpGet("expired-stock")]
    public async Task<ActionResult<IReadOnlyList<ExpiredStockReportRowResponse>>> GetExpiredStock(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        return Ok(await advancedReportService.GetExpiredStockReportAsync(filters, cancellationToken));
    }

    [HttpGet("value-at-risk")]
    public async Task<ActionResult<IReadOnlyList<ValueAtRiskReportRowResponse>>> GetValueAtRisk(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        return Ok(await advancedReportService.GetValueAtRiskReportAsync(filters, cancellationToken));
    }

    [HttpGet("supplier-exposure")]
    public async Task<ActionResult<IReadOnlyList<SupplierExposureReportRowResponse>>> GetSupplierExposure(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        return Ok(await advancedReportService.GetSupplierExposureReportAsync(filters, cancellationToken));
    }

    [HttpGet("expiring-soon/csv")]
    public async Task<IActionResult> ExportExpiringSoonCsv(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var rows = await advancedReportService.GetExpiringSoonReportAsync(filters, cancellationToken);
        var bytes = csvExportService.Export(
            ["Product", "Category", "Supplier", "Batch Number", "Expiration Date", "Days Remaining", "Quantity", "Unit Cost", "Stock Value"],
            rows.Select(x => new[]
            {
                x.Product,
                x.Category,
                x.Supplier,
                x.BatchNumber,
                x.ExpirationDate.ToString("yyyy-MM-dd"),
                x.DaysRemaining.ToString(),
                x.Quantity.ToString(),
                x.UnitCost.ToString("0.00"),
                x.StockValue.ToString("0.00")
            }));

        return File(bytes, "text/csv; charset=utf-8", BuildFileName("expiring-soon-report"));
    }

    [HttpGet("expired-stock/csv")]
    public async Task<IActionResult> ExportExpiredStockCsv(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var rows = await advancedReportService.GetExpiredStockReportAsync(filters, cancellationToken);
        var bytes = csvExportService.Export(
            ["Product", "Category", "Supplier", "Batch Number", "Expiration Date", "Days Expired", "Quantity", "Unit Cost", "Stock Value"],
            rows.Select(x => new[]
            {
                x.Product,
                x.Category,
                x.Supplier,
                x.BatchNumber,
                x.ExpirationDate.ToString("yyyy-MM-dd"),
                x.DaysExpired.ToString(),
                x.Quantity.ToString(),
                x.UnitCost.ToString("0.00"),
                x.StockValue.ToString("0.00")
            }));

        return File(bytes, "text/csv; charset=utf-8", BuildFileName("expired-stock-report"));
    }

    [HttpGet("value-at-risk/csv")]
    public async Task<IActionResult> ExportValueAtRiskCsv(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var rows = await advancedReportService.GetValueAtRiskReportAsync(filters, cancellationToken);
        var bytes = csvExportService.Export(
            ["Product", "Category", "Supplier", "Batch Number", "Expiration Date", "Alert Type", "Days Remaining", "Quantity", "Unit Cost", "Value At Risk"],
            rows.Select(x => new[]
            {
                x.Product,
                x.Category,
                x.Supplier,
                x.BatchNumber,
                x.ExpirationDate.ToString("yyyy-MM-dd"),
                x.AlertType,
                x.DaysRemaining.ToString(),
                x.Quantity.ToString(),
                x.UnitCost.ToString("0.00"),
                x.ValueAtRisk.ToString("0.00")
            }));

        return File(bytes, "text/csv; charset=utf-8", BuildFileName("value-at-risk-report"));
    }

    [HttpGet("supplier-exposure/csv")]
    public async Task<IActionResult> ExportSupplierExposureCsv(
        [FromQuery] ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var rows = await advancedReportService.GetSupplierExposureReportAsync(filters, cancellationToken);
        var bytes = csvExportService.Export(
            ["Supplier", "Product Count", "Batch Count", "Quantity At Risk", "Value At Risk", "Earliest Expiration Date"],
            rows.Select(x => new[]
            {
                x.Supplier,
                x.ProductCount.ToString(),
                x.BatchCount.ToString(),
                x.QuantityAtRisk.ToString(),
                x.ValueAtRisk.ToString("0.00"),
                x.EarliestExpirationDate?.ToString("yyyy-MM-dd") ?? string.Empty
            }));

        return File(bytes, "text/csv; charset=utf-8", BuildFileName("supplier-exposure-report"));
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

    private static string BuildFileName(string prefix)
    {
        return $"{prefix}-{DateTime.UtcNow:yyyyMMddHHmmss}.csv";
    }
}
