using System.ComponentModel.DataAnnotations;

namespace ExpiryGuard.Api.Contracts.Batches;

public sealed record StockDiscardRequest(
    [property: StringLength(500)] string? Notes,
    [property: Range(1, int.MaxValue)] int Quantity);
