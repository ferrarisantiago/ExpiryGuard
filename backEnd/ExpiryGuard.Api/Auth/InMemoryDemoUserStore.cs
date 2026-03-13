using ExpiryGuard.Api.Data;
using ExpiryGuard.Api.Models;

namespace ExpiryGuard.Api.Auth;

public sealed class InMemoryDemoUserStore(IPasswordHasher passwordHasher)
{
    private readonly SemaphoreSlim _seedLock = new(1, 1);
    private List<AppUser> _users = [];
    private bool _isSeeded;

    public async Task EnsureSeededAsync(CancellationToken cancellationToken = default)
    {
        if (_isSeeded)
        {
            return;
        }

        await _seedLock.WaitAsync(cancellationToken);

        try
        {
            if (_isSeeded)
            {
                return;
            }

            _users = DemoUsersFactory.Create(passwordHasher).ToList();
            _isSeeded = true;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    public async Task<AppUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        await EnsureSeededAsync(cancellationToken);

        return _users.SingleOrDefault(x => x.Email == email);
    }
}
