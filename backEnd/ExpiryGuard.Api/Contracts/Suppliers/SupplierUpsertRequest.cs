using System.ComponentModel.DataAnnotations;

namespace ExpiryGuard.Api.Contracts.Suppliers;

public sealed record SupplierUpsertRequest(
    [property: Required, StringLength(200, MinimumLength = 2)] string Name,
    [property: Required, StringLength(200, MinimumLength = 2)] string ContactName,
    [property: EmailAddress, StringLength(256)] string? Email,
    [property: StringLength(64)] string? Phone);
