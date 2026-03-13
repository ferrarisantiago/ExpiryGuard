namespace ExpiryGuard.Api.Contracts.Suppliers;

public sealed record SupplierResponse(
    Guid Id,
    string Name,
    string ContactName,
    string Email,
    string Phone,
    int ProductCount);
