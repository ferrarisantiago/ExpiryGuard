using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Data;

public sealed class DbSeeder(ExpiryGuardDbContext dbContext, IPasswordHasher passwordHasher)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.Users.AddRange(DemoUsersFactory.Create(passwordHasher));

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
