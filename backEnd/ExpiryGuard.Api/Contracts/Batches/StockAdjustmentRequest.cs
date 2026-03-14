using System.ComponentModel.DataAnnotations;

namespace ExpiryGuard.Api.Contracts.Batches;

public sealed record StockAdjustmentRequest(
    [property: StringLength(500)] string? Notes,
    int Quantity);
