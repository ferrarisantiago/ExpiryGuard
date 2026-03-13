using ExpiryGuard.Api.Data;
using ExpiryGuard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Auth;

public sealed class ResilientAuthUserStore(
    AuthStoreState storeState,
    ExpiryGuardDbContext dbContext,
    InMemoryDemoUserStore inMemoryDemoUserStore) : IAuthUserStore
{
    public async Task<AppUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (storeState.DatabaseAvailable)
        {
            return await dbContext.Users
                .SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
        }

        return await inMemoryDemoUserStore.FindByEmailAsync(email, cancellationToken);
    }
}
