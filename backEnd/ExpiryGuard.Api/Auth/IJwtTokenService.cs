using ExpiryGuard.Api.Contracts.Auth;
using ExpiryGuard.Api.Models;

namespace ExpiryGuard.Api.Auth;

public interface IJwtTokenService
{
    AuthResponse CreateToken(AppUser user);
}
