namespace ExpiryGuard.Api.Tests.TestInfrastructure;

public static class IntegrationTestSeedData
{
    public static readonly Guid SupplierId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid DairyProductId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid PantryProductId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    public static readonly Guid WarningBatchId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    public static readonly Guid CriticalBatchId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    public static readonly Guid ExpiredBatchId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
    public static readonly Guid NormalBatchId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid PantryBatchId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ExpiryGuardDbContext>();

        if (await dbContext.Suppliers.AnyAsync())
        {
            return;
        }

        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc.Date);

        var supplier = new Supplier
        {
            Id = SupplierId,
            Name = "Northwind Supply",
            ContactName = "Jordan Miles",
            Email = "jordan@northwind.test",
            Phone = "555-0100",
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        var dairyProduct = new Product
        {
            Id = DairyProductId,
            Name = "Fresh Milk",
            Category = "Dairy",
            SupplierId = SupplierId,
            UnitPrice = 4.50m,
            ShelfLifeDays = 30,
            IsActive = true,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        var pantryProduct = new Product
        {
            Id = PantryProductId,
            Name = "Tomato Soup",
            Category = "Pantry",
            SupplierId = SupplierId,
            UnitPrice = 6.25m,
            ShelfLifeDays = 180,
            IsActive = true,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };

        dbContext.Suppliers.Add(supplier);
        dbContext.Products.AddRange(dairyProduct, pantryProduct);
        dbContext.Batches.AddRange(
            CreateBatch(WarningBatchId, DairyProductId, "EG-WARN-01", today.AddDays(-15), today.AddDays(20), 10, 2.50m, nowUtc),
            CreateBatch(CriticalBatchId, DairyProductId, "EG-CRIT-01", today.AddDays(-18), today.AddDays(5), 6, 4.00m, nowUtc),
            CreateBatch(ExpiredBatchId, DairyProductId, "EG-EXP-01", today.AddDays(-30), today.AddDays(-2), 3, 5.00m, nowUtc),
            CreateBatch(NormalBatchId, DairyProductId, "EG-NORM-01", today.AddDays(-3), today.AddDays(60), 7, 1.50m, nowUtc),
            CreateBatch(PantryBatchId, PantryProductId, "EG-PANTRY-01", today.AddDays(-40), today.AddDays(12), 9, 5.25m, nowUtc));

        await dbContext.SaveChangesAsync();

        var batchAlertService = scope.ServiceProvider.GetRequiredService<BatchAlertService>();
        await batchAlertService.RefreshAlertsAsync(CancellationToken.None);
    }

    private static Batch CreateBatch(
        Guid id,
        Guid productId,
        string batchNumber,
        DateOnly manufactureDate,
        DateOnly expirationDate,
        int quantity,
        decimal unitCost,
        DateTime nowUtc)
    {
        return new Batch
        {
            Id = id,
            ProductId = productId,
            BatchNumber = batchNumber,
            ManufactureDate = manufactureDate,
            ExpirationDate = expirationDate,
            Quantity = quantity,
            UnitCost = unitCost,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
    }
}
