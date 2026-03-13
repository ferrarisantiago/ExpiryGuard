using ExpiryGuard.Api.Auth;
using Microsoft.AspNetCore.Mvc;

namespace ExpiryGuard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SystemController(AuthStoreState authStoreState) : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "ok",
            service = "ExpiryGuard.Api",
            authStore = authStoreState.ActiveProvider,
            timestampUtc = DateTime.UtcNow
        });
    }
}
