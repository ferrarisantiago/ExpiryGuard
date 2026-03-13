using ExpiryGuard.Api.Models;

namespace ExpiryGuard.Api.Auth;

public interface IAuthUserStore
{
    Task<AppUser?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);
}
