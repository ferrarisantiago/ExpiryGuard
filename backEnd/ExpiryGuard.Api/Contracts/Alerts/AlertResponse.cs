namespace ExpiryGuard.Api.Contracts.Alerts;

public sealed record AlertResponse(
    Guid Id,
    Guid BatchId,
    string AlertType,
    DateTime CreatedAt,
    string Product,
    string BatchNumber,
    DateOnly ExpirationDate,
    int DaysRemaining,
    int Quantity,
    decimal ValueAtRisk);
