namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record ExpiringByCategoryResponse(
    string Category,
    int ProductCount,
    int BatchCount,
    decimal ValueAtRisk);
