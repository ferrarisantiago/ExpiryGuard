using ExpiryGuard.Api.Auth;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Data;

public sealed class AuthBootstrapper(
    AuthStoreState storeState,
    ExpiryGuardDbContext dbContext,
    InventorySchemaBootstrapper inventorySchemaBootstrapper,
    DbSeeder dbSeeder,
    InMemoryDemoUserStore inMemoryDemoUserStore,
    ILogger<AuthBootstrapper> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
            await inventorySchemaBootstrapper.EnsureSchemaAsync(cancellationToken);
            await dbSeeder.SeedAsync(cancellationToken);

            storeState.DatabaseAvailable = true;
            storeState.ActiveProvider = "SqlServer";
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "SQL Server startup failed. Falling back to in-memory demo users for Phase 1.");

            await inMemoryDemoUserStore.EnsureSeededAsync(cancellationToken);

            storeState.DatabaseAvailable = false;
            storeState.ActiveProvider = "InMemoryFallback";
        }
    }
}
