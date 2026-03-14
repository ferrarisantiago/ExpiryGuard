using ExpiryGuard.Api.Contracts.Reports;
using ExpiryGuard.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Services;

public sealed class AdvancedReportService(
    ExpiryGuardDbContext dbContext,
    BatchAlertService batchAlertService)
{
    private sealed record BatchReportRow(
        Guid BatchId,
        Guid ProductId,
        string ProductName,
        string Category,
        Guid SupplierId,
        string SupplierName,
        string BatchNumber,
        DateOnly ExpirationDate,
        int Quantity,
        decimal UnitCost,
        decimal StockValue,
        int DaysRemaining,
        int DaysExpired,
        string AlertType);

    public async Task<IReadOnlyList<ExpiringSoonReportRowResponse>> GetExpiringSoonReportAsync(
        ReportFiltersQuery filters,
        CancellationToken cancellationToken = default)
    {
        var rows = await GetUpcomingBatchRowsAsync(filters, cancellationToken);

        return rows
            .Select(x => new ExpiringSoonReportRowResponse(
                x.BatchId,
                x.ProductName,
                x.Category,
                x.SupplierId,
                x.SupplierName,
                x.BatchNumber,
                x.ExpirationDate,
                x.DaysRemaining,
                x.Quantity,
                x.UnitCost,
                x.StockValue))
            .ToList();
    }

    public async Task<IReadOnlyList<ExpiredStockReportRowResponse>> GetExpiredStockReportAsync(
        ReportFiltersQuery filters,
        CancellationToken cancellationToken = default)
    {
        var rows = await GetExpiredBatchRowsAsync(filters, cancellationToken);

        return rows
            .Select(x => new ExpiredStockReportRowResponse(
                x.BatchId,
                x.ProductName,
                x.Category,
                x.SupplierId,
                x.SupplierName,
                x.BatchNumber,
                x.ExpirationDate,
                x.DaysExpired,
                x.Quantity,
                x.UnitCost,
                x.StockValue))
            .ToList();
    }

    public async Task<IReadOnlyList<ValueAtRiskReportRowResponse>> GetValueAtRiskReportAsync(
        ReportFiltersQuery filters,
        CancellationToken cancellationToken = default)
    {
        var rows = await GetAtRiskBatchRowsAsync(filters, cancellationToken);

        return rows
            .Select(x => new ValueAtRiskReportRowResponse(
                x.BatchId,
                x.ProductName,
                x.Category,
                x.SupplierId,
                x.SupplierName,
                x.BatchNumber,
                x.ExpirationDate,
                x.AlertType,
                x.DaysRemaining,
                x.Quantity,
                x.UnitCost,
                x.StockValue))
            .ToList();
    }

    public async Task<IReadOnlyList<SupplierExposureReportRowResponse>> GetSupplierExposureReportAsync(
        ReportFiltersQuery filters,
        CancellationToken cancellationToken = default)
    {
        var rows = await GetAtRiskBatchRowsAsync(filters, cancellationToken);

        return rows
            .GroupBy(x => new { x.SupplierId, x.SupplierName })
            .Select(group => new SupplierExposureReportRowResponse(
                group.Key.SupplierId,
                group.Key.SupplierName,
                group.Select(x => x.ProductId).Distinct().Count(),
                group.Count(),
                group.Sum(x => x.Quantity),
                decimal.Round(group.Sum(x => x.StockValue), 2, MidpointRounding.AwayFromZero),
                group.Min(x => x.ExpirationDate)))
            .OrderByDescending(x => x.ValueAtRisk)
            .ThenBy(x => x.Supplier)
            .ToList();
    }

    private async Task<List<BatchReportRow>> GetUpcomingBatchRowsAsync(
        ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var (startDate, endDate) = ResolveUpcomingRange(filters, today);

        var batches = await CreateBaseQuery(filters)
            .Where(x => x.ExpirationDate >= startDate && x.ExpirationDate <= endDate)
            .OrderBy(x => x.ExpirationDate)
            .ThenBy(x => x.Product.Name)
            .ToListAsync(cancellationToken);

        return batches.Select(x => MapBatchRow(x, today)).ToList();
    }

    private async Task<List<BatchReportRow>> GetExpiredBatchRowsAsync(
        ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var (startDate, endDate) = ResolveExpiredRange(filters, today);

        var batches = await CreateBaseQuery(filters)
            .Where(x => x.ExpirationDate >= startDate && x.ExpirationDate <= endDate && x.ExpirationDate < today)
            .OrderByDescending(x => x.ExpirationDate)
            .ThenBy(x => x.Product.Name)
            .ToListAsync(cancellationToken);

        return batches.Select(x => MapBatchRow(x, today)).ToList();
    }

    private async Task<List<BatchReportRow>> GetAtRiskBatchRowsAsync(
        ReportFiltersQuery filters,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var query = CreateBaseQuery(filters);

        if (string.Equals(filters.Timeframe, ReportTimeframes.CustomRange, StringComparison.OrdinalIgnoreCase))
        {
            var startDate = filters.StartDate ?? today;
            var endDate = filters.EndDate ?? startDate;

            query = query.Where(x => x.ExpirationDate >= startDate && x.ExpirationDate <= endDate);
        }
        else
        {
            var endDate = string.Equals(filters.Timeframe, ReportTimeframes.Next7Days, StringComparison.OrdinalIgnoreCase)
                ? today.AddDays(7)
                : today.AddDays(30);

            query = query.Where(x => x.ExpirationDate <= endDate);
        }

        var batches = await query
            .OrderBy(x => x.ExpirationDate)
            .ThenBy(x => x.Product.Name)
            .ToListAsync(cancellationToken);

        return batches.Select(x => MapBatchRow(x, today)).ToList();
    }

    private IQueryable<Models.Batch> CreateBaseQuery(ReportFiltersQuery filters)
    {
        var query = dbContext.Batches
            .AsNoTracking()
            .Include(x => x.Product)
            .ThenInclude(x => x.Supplier)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filters.Category))
        {
            var category = filters.Category.Trim();
            query = query.Where(x => x.Product.Category == category);
        }

        if (filters.SupplierId is Guid supplierId)
        {
            query = query.Where(x => x.Product.SupplierId == supplierId);
        }

        return query;
    }

    private BatchReportRow MapBatchRow(Models.Batch batch, DateOnly today)
    {
        var alert = batchAlertService.CreateAlert(batch, batch.Product.Name, today);

        return new BatchReportRow(
            batch.Id,
            batch.ProductId,
            batch.Product.Name,
            string.IsNullOrWhiteSpace(batch.Product.Category) ? "Uncategorized" : batch.Product.Category.Trim(),
            batch.Product.SupplierId,
            batch.Product.Supplier.Name,
            batch.BatchNumber,
            batch.ExpirationDate,
            batch.Quantity,
            batch.UnitCost,
            decimal.Round(batch.Quantity * batch.UnitCost, 2, MidpointRounding.AwayFromZero),
            alert.DaysRemaining,
            Math.Max(today.DayNumber - batch.ExpirationDate.DayNumber, 0),
            alert.AlertType);
    }

    private static (DateOnly StartDate, DateOnly EndDate) ResolveUpcomingRange(ReportFiltersQuery filters, DateOnly today)
    {
        if (string.Equals(filters.Timeframe, ReportTimeframes.CustomRange, StringComparison.OrdinalIgnoreCase))
        {
            return (filters.StartDate ?? today, filters.EndDate ?? today);
        }

        return string.Equals(filters.Timeframe, ReportTimeframes.Next7Days, StringComparison.OrdinalIgnoreCase)
            ? (today, today.AddDays(7))
            : (today, today.AddDays(30));
    }

    private static (DateOnly StartDate, DateOnly EndDate) ResolveExpiredRange(ReportFiltersQuery filters, DateOnly today)
    {
        if (string.Equals(filters.Timeframe, ReportTimeframes.CustomRange, StringComparison.OrdinalIgnoreCase))
        {
            return (filters.StartDate ?? today.AddDays(-30), filters.EndDate ?? today.AddDays(-1));
        }

        return string.Equals(filters.Timeframe, ReportTimeframes.Next7Days, StringComparison.OrdinalIgnoreCase)
            ? (today.AddDays(-7), today.AddDays(-1))
            : (today.AddDays(-30), today.AddDays(-1));
    }
}
