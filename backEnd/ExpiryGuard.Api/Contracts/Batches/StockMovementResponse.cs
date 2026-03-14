namespace ExpiryGuard.Api.Contracts.Batches;

public sealed record StockMovementResponse(
    Guid Id,
    Guid BatchId,
    string MovementType,
    int Quantity,
    DateTime CreatedAt,
    string CreatedBy,
    string? Notes);
