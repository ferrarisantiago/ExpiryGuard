namespace ExpiryGuard.Api.Contracts.Products;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string Category,
    Guid SupplierId,
    string SupplierName,
    decimal UnitPrice,
    int ShelfLifeDays,
    bool IsActive);
