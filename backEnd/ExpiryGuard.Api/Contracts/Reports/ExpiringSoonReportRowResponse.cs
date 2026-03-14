namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record ExpiringSoonReportRowResponse(
    Guid BatchId,
    string Product,
    string Category,
    Guid SupplierId,
    string Supplier,
    string BatchNumber,
    DateOnly ExpirationDate,
    int DaysRemaining,
    int Quantity,
    decimal UnitCost,
    decimal StockValue);
