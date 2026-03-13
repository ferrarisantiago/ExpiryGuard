using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Models;

namespace ExpiryGuard.Api.Data;

public static class DemoUsersFactory
{
    public static IReadOnlyList<AppUser> Create(IPasswordHasher passwordHasher)
    {
        return
        [
            CreateUser(passwordHasher, "admin@local", "Admin User", AppRoles.Admin),
            CreateUser(passwordHasher, "manager@local", "Inventory Manager", AppRoles.InventoryManager),
            CreateUser(passwordHasher, "viewer@local", "Read Only Viewer", AppRoles.Viewer)
        ];
    }

    private static AppUser CreateUser(IPasswordHasher passwordHasher, string email, string displayName, string role)
    {
        var password = passwordHasher.HashPassword("Password123!");

        return new AppUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = displayName,
            Role = role,
            PasswordHash = password.Hash,
            PasswordSalt = password.Salt,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}
