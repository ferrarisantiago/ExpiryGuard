namespace ExpiryGuard.Api.Auth;

public sealed class AuthStoreState
{
    public bool DatabaseAvailable { get; set; } = true;
    public string ActiveProvider { get; set; } = "SqlServer";
}
