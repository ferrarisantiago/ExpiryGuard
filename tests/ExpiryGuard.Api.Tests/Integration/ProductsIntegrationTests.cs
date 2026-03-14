using ExpiryGuard.Api.Tests.TestInfrastructure;

namespace ExpiryGuard.Api.Tests.Integration;

[Collection(TestApiCollection.Name)]
public sealed class ProductsIntegrationTests(TestWebApplicationFactory factory)
{
    [Fact]
    public async Task ProductsEndpoint_ReturnsSeededCatalog()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var products = await response.Content.ReadFromJsonAsync<List<ProductResponse>>();
        Assert.NotNull(products);
        Assert.Contains(products, x => x.Name == "Fresh Milk" && x.Category == "Dairy");
        Assert.Contains(products, x => x.Name == "Tomato Soup" && x.Category == "Pantry");
    }
}
