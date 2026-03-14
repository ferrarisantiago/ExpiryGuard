using ExpiryGuard.Api.Contracts.Reports;
using ExpiryGuard.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Services;

public sealed class DashboardReportService(ExpiryGuardDbContext dbContext)
{
    private sealed record BatchReportRow(
        Guid ProductId,
        string ProductName,
        string Category,
        DateOnly ExpirationDate,
        int Quantity,
        decimal UnitCost);

    public async Task<DashboardSummaryResponse> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var atRiskEndDate = today.AddDays(30);

        var productCountTask = dbContext.Products.CountAsync(cancellationToken);
        var supplierCountTask = dbContext.Suppliers.CountAsync(cancellationToken);

        var batchSnapshot = await dbContext.Batches
            .AsNoTracking()
            .Include(x => x.Product)
            .Select(x => new BatchReportRow(
                x.ProductId,
                x.Product.Name,
                x.Product.Category,
                x.ExpirationDate,
                x.Quantity,
                x.UnitCost))
            .ToListAsync(cancellationToken);

        await Task.WhenAll(productCountTask, supplierCountTask);

        var expiringIn30Days = batchSnapshot.Count(x => x.ExpirationDate >= today && x.ExpirationDate <= atRiskEndDate);
        var expiringIn7Days = batchSnapshot.Count(x => x.ExpirationDate >= today && x.ExpirationDate <= today.AddDays(7));
        var expiredBatches = batchSnapshot.Count(x => x.ExpirationDate < today);
        var totalStockValueAtRisk = batchSnapshot
            .Where(x => x.ExpirationDate <= atRiskEndDate)
            .Sum(x => decimal.Round(x.Quantity * x.UnitCost, 2, MidpointRounding.AwayFromZero));

        var monthlyTrend = BuildMonthlyTrend(batchSnapshot, today);

        return new DashboardSummaryResponse(
            expiringIn30Days,
            expiringIn7Days,
            expiredBatches,
            totalStockValueAtRisk,
            productCountTask.Result,
            supplierCountTask.Result,
            monthlyTrend);
    }

    public async Task<IReadOnlyList<ExpiringByCategoryResponse>> GetExpiringByCategoryAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var atRiskEndDate = today.AddDays(30);

        var rows = await dbContext.Batches
            .AsNoTracking()
            .Include(x => x.Product)
            .Where(x => x.ExpirationDate <= atRiskEndDate)
            .Select(x => new BatchReportRow(
                x.ProductId,
                x.Product.Name,
                x.Product.Category,
                x.ExpirationDate,
                x.Quantity,
                x.UnitCost))
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => string.IsNullOrWhiteSpace(x.Category) ? "Uncategorized" : x.Category.Trim())
            .Select(group => new ExpiringByCategoryResponse(
                group.Key,
                group.Select(x => x.ProductId).Distinct().Count(),
                group.Count(),
                decimal.Round(group.Sum(x => x.Quantity * x.UnitCost), 2, MidpointRounding.AwayFromZero)))
            .OrderByDescending(x => x.ProductCount)
            .ThenByDescending(x => x.ValueAtRisk)
            .ToList();
    }

    public async Task<IReadOnlyList<TopRiskProductResponse>> GetTopRiskProductsAsync(CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var atRiskEndDate = today.AddDays(30);

        var rows = await dbContext.Batches
            .AsNoTracking()
            .Include(x => x.Product)
            .Where(x => x.ExpirationDate <= atRiskEndDate)
            .Select(x => new BatchReportRow(
                x.ProductId,
                x.Product.Name,
                x.Product.Category,
                x.ExpirationDate,
                x.Quantity,
                x.UnitCost))
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => new { x.ProductId, x.ProductName, x.Category })
            .Select(group => new TopRiskProductResponse(
                group.Key.ProductId,
                group.Key.ProductName,
                string.IsNullOrWhiteSpace(group.Key.Category) ? "Uncategorized" : group.Key.Category.Trim(),
                group.Count(),
                group.Sum(x => x.Quantity),
                decimal.Round(group.Sum(x => x.Quantity * x.UnitCost), 2, MidpointRounding.AwayFromZero)))
            .OrderByDescending(x => x.ValueAtRisk)
            .ThenByDescending(x => x.BatchCount)
            .Take(5)
            .ToList();
    }

    private static IReadOnlyList<MonthlyExpirationTrendPointResponse> BuildMonthlyTrend(
        IEnumerable<BatchReportRow> batchSnapshot,
        DateOnly today)
    {
        var monthStarts = Enumerable.Range(0, 6)
            .Select(offset =>
            {
                var date = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(offset);
                return DateOnly.FromDateTime(date);
            })
            .ToList();

        return monthStarts
            .Select(monthStart =>
            {
                var nextMonthStart = monthStart.AddMonths(1);
                var monthRows = batchSnapshot
                    .Where(x => x.ExpirationDate >= monthStart && x.ExpirationDate < nextMonthStart)
                    .ToList();

                return new MonthlyExpirationTrendPointResponse(
                    monthStart.ToString("MMM yyyy"),
                    monthRows.Count,
                    decimal.Round(monthRows.Sum(x => x.Quantity * x.UnitCost), 2, MidpointRounding.AwayFromZero));
            })
            .ToList();
    }
}
