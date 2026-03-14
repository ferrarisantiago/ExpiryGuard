namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record TopRiskProductResponse(
    Guid ProductId,
    string ProductName,
    string Category,
    int BatchCount,
    int QuantityAtRisk,
    decimal ValueAtRisk);
