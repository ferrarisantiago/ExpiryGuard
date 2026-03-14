using ExpiryGuard.Api.Tests.TestInfrastructure;

namespace ExpiryGuard.Api.Tests.Unit;

public sealed class BatchAlertServiceTests
{
    [Theory]
    [InlineData(45, BatchAlertService.Normal)]
    [InlineData(30, BatchAlertService.Warning)]
    [InlineData(7, BatchAlertService.Critical)]
    [InlineData(-1, BatchAlertService.Expired)]
    public void GetAlertType_ReturnsExpectedStatus(int daysOffset, string expected)
    {
        var today = new DateOnly(2026, 3, 14);
        var expirationDate = today.AddDays(daysOffset);

        var actual = BatchAlertService.GetAlertType(expirationDate, today);

        Assert.Equal(expected, actual);
    }

    [Fact]
    public async Task CreateAlert_CalculatesDaysRemainingAndValueAtRisk()
    {
        await using var scope = new TestDbContextScope();
        var service = new BatchAlertService(scope.DbContext);
        var today = new DateOnly(2026, 3, 14);

        var batch = new Batch
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            BatchNumber = "EG-UNIT-01",
            ManufactureDate = today.AddDays(-20),
            ExpirationDate = today.AddDays(5),
            Quantity = 8,
            UnitCost = 3.25m,
            CreatedAtUtc = today.AddDays(-20).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            UpdatedAtUtc = today.AddDays(-1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc)
        };

        var alert = service.CreateAlert(batch, "Fresh Milk", today);

        Assert.Equal(BatchAlertService.Critical, alert.AlertType);
        Assert.Equal(5, alert.DaysRemaining);
        Assert.Equal(26.00m, alert.ValueAtRisk);
        Assert.Equal(batch.Id, alert.BatchId);
    }
}
