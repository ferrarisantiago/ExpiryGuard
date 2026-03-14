namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record ExpiredStockReportRowResponse(
    Guid BatchId,
    string Product,
    string Category,
    Guid SupplierId,
    string Supplier,
    string BatchNumber,
    DateOnly ExpirationDate,
    int DaysExpired,
    int Quantity,
    decimal UnitCost,
    decimal StockValue);
