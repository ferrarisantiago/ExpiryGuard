using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Contracts.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpiryGuard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ModulesController : ControllerBase
{
    [HttpGet("dashboard")]
    public ActionResult<PlaceholderResponse> Dashboard()
    {
        return Ok(new PlaceholderResponse(
            "Dashboard",
            "Dashboard metrics will be added in a later phase.",
            AppRoles.Viewer));
    }

    [HttpGet("products")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public ActionResult<PlaceholderResponse> Products()
    {
        return Ok(new PlaceholderResponse(
            "Products",
            "Product management will be implemented after the authentication phase.",
            AppRoles.InventoryManager));
    }

    [HttpGet("suppliers")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public ActionResult<PlaceholderResponse> Suppliers()
    {
        return Ok(new PlaceholderResponse(
            "Suppliers",
            "Supplier workflows are intentionally placeholder-only in Phase 1.",
            AppRoles.InventoryManager));
    }

    [HttpGet("batches")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public ActionResult<PlaceholderResponse> Batches()
    {
        return Ok(new PlaceholderResponse(
            "Batches",
            "Batch tracking endpoints will be added once core inventory logic starts.",
            AppRoles.InventoryManager));
    }

    [HttpGet("alerts")]
    public ActionResult<PlaceholderResponse> Alerts()
    {
        return Ok(new PlaceholderResponse(
            "Alerts",
            "Alert rules and notification logic are not part of Phase 1.",
            AppRoles.Viewer));
    }

    [HttpGet("reports")]
    public ActionResult<PlaceholderResponse> Reports()
    {
        return Ok(new PlaceholderResponse(
            "Reports",
            "Reporting datasets and exports will be built in a future phase.",
            AppRoles.Viewer));
    }
}
