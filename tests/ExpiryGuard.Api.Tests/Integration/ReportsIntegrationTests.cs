using ExpiryGuard.Api.Tests.TestInfrastructure;

namespace ExpiryGuard.Api.Tests.Integration;

[Collection(TestApiCollection.Name)]
public sealed class ReportsIntegrationTests(TestWebApplicationFactory factory)
{
    [Fact]
    public async Task ReportsEndpoint_ReturnsValueAtRiskRows()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync($"/api/reports/value-at-risk?timeframe={ReportTimeframes.Next30Days}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var rows = await response.Content.ReadFromJsonAsync<List<ValueAtRiskReportRowResponse>>();
        Assert.NotNull(rows);
        Assert.Contains(rows, x => x.BatchNumber == "EG-WARN-01" && x.ValueAtRisk == 25.00m);
        Assert.Contains(rows, x => x.BatchNumber == "EG-CRIT-01" && x.ValueAtRisk == 24.00m);
    }
}
