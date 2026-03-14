namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record ValueAtRiskReportRowResponse(
    Guid BatchId,
    string Product,
    string Category,
    Guid SupplierId,
    string Supplier,
    string BatchNumber,
    DateOnly ExpirationDate,
    string AlertType,
    int DaysRemaining,
    int Quantity,
    decimal UnitCost,
    decimal ValueAtRisk);
