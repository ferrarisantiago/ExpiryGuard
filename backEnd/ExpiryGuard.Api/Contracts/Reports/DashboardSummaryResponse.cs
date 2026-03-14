namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record DashboardSummaryResponse(
    int BatchesExpiringIn30Days,
    int BatchesExpiringIn7Days,
    int ExpiredBatches,
    decimal TotalStockValueAtRisk,
    int TotalProducts,
    int TotalSuppliers,
    IReadOnlyList<MonthlyExpirationTrendPointResponse> MonthlyExpirationTrend);
