namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record MonthlyExpirationTrendPointResponse(
    string MonthLabel,
    int BatchCount,
    decimal ValueAtRisk);
