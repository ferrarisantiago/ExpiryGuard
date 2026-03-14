using ExpiryGuard.Api.Tests.TestInfrastructure;

namespace ExpiryGuard.Api.Tests.Unit;

public sealed class AdvancedReportServiceTests
{
    [Fact]
    public async Task GetValueAtRiskReportAsync_CalculatesStockValueAndAlertType()
    {
        await using var scope = new TestDbContextScope();
        var dbContext = scope.DbContext;
        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc.Date);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            Name = "Value Supplier",
            ContactName = "Taylor",
            Email = "value@supplier.test",
            Phone = "555-1000",
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = "High Risk Yogurt",
            Category = "Dairy",
            SupplierId = supplier.Id,
            UnitPrice = 7.50m,
            ShelfLifeDays = 21,
            IsActive = true,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        dbContext.Suppliers.Add(supplier);
        dbContext.Products.Add(product);
        dbContext.Batches.AddRange(
            new Batch
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                BatchNumber = "VAR-CRIT-01",
                ManufactureDate = today.AddDays(-10),
                ExpirationDate = today.AddDays(4),
                Quantity = 10,
                UnitCost = 2.50m,
                CreatedAtUtc = nowUtc,
                UpdatedAtUtc = nowUtc
            },
            new Batch
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                BatchNumber = "VAR-LATER-01",
                ManufactureDate = today.AddDays(-2),
                ExpirationDate = today.AddDays(45),
                Quantity = 20,
                UnitCost = 1.25m,
                CreatedAtUtc = nowUtc,
                UpdatedAtUtc = nowUtc
            });

        await dbContext.SaveChangesAsync();

        var service = new AdvancedReportService(dbContext, new BatchAlertService(dbContext));

        var rows = await service.GetValueAtRiskReportAsync(new ReportFiltersQuery
        {
            Timeframe = ReportTimeframes.Next30Days
        });

        var row = Assert.Single(rows);
        Assert.Equal("VAR-CRIT-01", row.BatchNumber);
        Assert.Equal(BatchAlertService.Critical, row.AlertType);
        Assert.Equal(25.00m, row.ValueAtRisk);
        Assert.Equal(10, row.Quantity);
    }
}
