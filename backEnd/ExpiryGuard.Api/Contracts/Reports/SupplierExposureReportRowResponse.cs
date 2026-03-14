namespace ExpiryGuard.Api.Contracts.Reports;

public sealed record SupplierExposureReportRowResponse(
    Guid SupplierId,
    string Supplier,
    int ProductCount,
    int BatchCount,
    int QuantityAtRisk,
    decimal ValueAtRisk,
    DateOnly? EarliestExpirationDate);
