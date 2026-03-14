namespace ExpiryGuard.Api.Contracts.Products;

public sealed record FifoRecommendationBatchResponse(
    Guid BatchId,
    string BatchNumber,
    DateOnly ManufactureDate,
    DateOnly ExpirationDate,
    int Quantity,
    int Rank,
    bool IsUseFirst);
