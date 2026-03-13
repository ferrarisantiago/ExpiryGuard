namespace ExpiryGuard.Api.Contracts.Alerts;

public sealed record AlertSummaryResponse(
    int TotalCount,
    int NormalCount,
    int WarningCount,
    int CriticalCount,
    int ExpiredCount,
    decimal TotalValueAtRisk,
    decimal ExpiringSoonValueAtRisk,
    decimal ExpiredValueAtRisk);
