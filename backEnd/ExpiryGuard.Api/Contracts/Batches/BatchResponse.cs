namespace ExpiryGuard.Api.Contracts.Batches;

public sealed record BatchResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string SupplierName,
    string BatchNumber,
    DateOnly ManufactureDate,
    DateOnly ExpirationDate,
    int Quantity,
    decimal UnitCost);
