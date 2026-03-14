using ExpiryGuard.Api.Tests.TestInfrastructure;

namespace ExpiryGuard.Api.Tests.Integration;

[Collection(TestApiCollection.Name)]
public sealed class AuthIntegrationTests(TestWebApplicationFactory factory)
{
    [Fact]
    public async Task Login_ReturnsJwtAndUserProfile()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "admin@local",
            Password = "Password123!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.AccessToken));
        Assert.Equal("admin@local", payload.User.Email);
        Assert.Equal(AppRoles.Admin, payload.User.Role);
    }
}
