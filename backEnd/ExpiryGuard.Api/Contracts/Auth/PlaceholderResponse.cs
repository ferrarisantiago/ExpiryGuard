namespace ExpiryGuard.Api.Contracts.Auth;

public sealed record PlaceholderResponse(
    string Section,
    string Message,
    string MinimumRole);
