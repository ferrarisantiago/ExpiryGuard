using ExpiryGuard.Api.Tests.TestInfrastructure;

namespace ExpiryGuard.Api.Tests.Integration;

[Collection(TestApiCollection.Name)]
public sealed class AlertsIntegrationTests(TestWebApplicationFactory factory)
{
    [Fact]
    public async Task AlertsEndpoint_ReturnsCurrentAlertsForSeededInventory()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/alerts");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var alerts = await response.Content.ReadFromJsonAsync<List<AlertResponse>>();
        Assert.NotNull(alerts);
        Assert.Contains(alerts, x => x.BatchNumber == "EG-CRIT-01" && x.AlertType == BatchAlertService.Critical);
        Assert.Contains(alerts, x => x.BatchNumber == "EG-EXP-01" && x.AlertType == BatchAlertService.Expired);
    }
}
