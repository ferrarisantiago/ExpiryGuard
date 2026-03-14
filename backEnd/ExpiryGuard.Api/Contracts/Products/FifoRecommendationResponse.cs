namespace ExpiryGuard.Api.Contracts.Products;

public sealed record FifoRecommendationResponse(
    Guid ProductId,
    string ProductName,
    IReadOnlyList<FifoRecommendationBatchResponse> Batches);
