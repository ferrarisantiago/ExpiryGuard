using ExpiryGuard.Api.Tests.TestInfrastructure;

namespace ExpiryGuard.Api.Tests.Unit;

public sealed class FifoRecommendationTests
{
    [Fact]
    public async Task GetFifoRecommendation_OrdersByExpirationThenManufactureAndSkipsZeroQuantity()
    {
        await using var scope = new TestDbContextScope();
        var dbContext = scope.DbContext;
        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc.Date);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            Name = "FIFO Supplier",
            ContactName = "Morgan",
            Email = "fifo@supplier.test",
            Phone = "555-2000",
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = "Frozen Peas",
            Category = "Frozen",
            SupplierId = supplier.Id,
            UnitPrice = 3.10m,
            ShelfLifeDays = 120,
            IsActive = true,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        dbContext.Suppliers.Add(supplier);
        dbContext.Products.Add(product);
        dbContext.Batches.AddRange(
            CreateBatch(product.Id, "FIFO-NEAREST", today.AddDays(-10), today.AddDays(3), 5, nowUtc),
            CreateBatch(product.Id, "FIFO-OLDER", today.AddDays(-40), today.AddDays(10), 4, nowUtc),
            CreateBatch(product.Id, "FIFO-NEWER", today.AddDays(-15), today.AddDays(10), 6, nowUtc),
            CreateBatch(product.Id, "FIFO-ZERO", today.AddDays(-50), today.AddDays(1), 0, nowUtc));

        await dbContext.SaveChangesAsync();

        var controller = new ProductsController(dbContext, new AuthStoreState
        {
            DatabaseAvailable = true,
            ActiveProvider = "SqliteTest"
        });

        var actionResult = await controller.GetFifoRecommendation(product.Id, CancellationToken.None);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var recommendation = Assert.IsType<FifoRecommendationResponse>(okResult.Value);

        Assert.Collection(
            recommendation.Batches,
            first =>
            {
                Assert.Equal("FIFO-NEAREST", first.BatchNumber);
                Assert.True(first.IsUseFirst);
                Assert.Equal(1, first.Rank);
            },
            second =>
            {
                Assert.Equal("FIFO-OLDER", second.BatchNumber);
                Assert.False(second.IsUseFirst);
                Assert.Equal(2, second.Rank);
            },
            third =>
            {
                Assert.Equal("FIFO-NEWER", third.BatchNumber);
                Assert.Equal(3, third.Rank);
            });
    }

    private static Batch CreateBatch(
        Guid productId,
        string batchNumber,
        DateOnly manufactureDate,
        DateOnly expirationDate,
        int quantity,
        DateTime nowUtc)
    {
        return new Batch
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            BatchNumber = batchNumber,
            ManufactureDate = manufactureDate,
            ExpirationDate = expirationDate,
            Quantity = quantity,
            UnitCost = 1.00m,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }
}
