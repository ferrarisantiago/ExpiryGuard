using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Contracts.Suppliers;
using ExpiryGuard.Api.Data;
using ExpiryGuard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SuppliersController(ExpiryGuardDbContext dbContext, AuthStoreState storeState) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierResponse>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        IQueryable<SupplierResponse> query = dbContext.Suppliers
            .AsNoTracking()
            .Select(x => new SupplierResponse(
                x.Id,
                x.Name,
                x.ContactName,
                x.Email,
                x.Phone,
                x.Products.Count(product => !product.IsDeleted)));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.Name, pattern) ||
                EF.Functions.Like(x.ContactName, pattern) ||
                EF.Functions.Like(x.Email, pattern) ||
                EF.Functions.Like(x.Phone, pattern));
        }

        return Ok(await query.OrderBy(x => x.Name).ToListAsync(cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupplierResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var supplier = await dbContext.Suppliers
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new SupplierResponse(
                x.Id,
                x.Name,
                x.ContactName,
                x.Email,
                x.Phone,
                x.Products.Count(product => !product.IsDeleted)))
            .SingleOrDefaultAsync(cancellationToken);

        return supplier is null ? NotFound() : Ok(supplier);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<SupplierResponse>> Create(
        SupplierUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var now = DateTime.UtcNow;
        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            ContactName = request.ContactName.Trim(),
            Email = request.Email?.Trim() ?? string.Empty,
            Phone = request.Phone?.Trim() ?? string.Empty,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        dbContext.Suppliers.Add(supplier);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = supplier.Id }, MapSupplier(supplier, 0));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<SupplierResponse>> Update(
        Guid id,
        SupplierUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var supplier = await dbContext.Suppliers.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (supplier is null)
        {
            return NotFound();
        }

        supplier.Name = request.Name.Trim();
        supplier.ContactName = request.ContactName.Trim();
        supplier.Email = request.Email?.Trim() ?? string.Empty;
        supplier.Phone = request.Phone?.Trim() ?? string.Empty;
        supplier.UpdatedAtUtc = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        var productCount = await dbContext.Products.CountAsync(x => x.SupplierId == id, cancellationToken);
        return Ok(MapSupplier(supplier, productCount));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var supplier = await dbContext.Suppliers.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (supplier is null)
        {
            return NotFound();
        }

        var hasProducts = await dbContext.Products.AnyAsync(x => x.SupplierId == id, cancellationToken);

        if (hasProducts)
        {
            return Conflict(new { message = "Suppliers with active products cannot be deleted." });
        }

        supplier.IsDeleted = true;
        supplier.DeletedAtUtc = DateTime.UtcNow;
        supplier.UpdatedAtUtc = supplier.DeletedAtUtc.Value;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static SupplierResponse MapSupplier(Supplier supplier, int productCount)
    {
        return new SupplierResponse(
            supplier.Id,
            supplier.Name,
            supplier.ContactName,
            supplier.Email,
            supplier.Phone,
            productCount);
    }

    private ObjectResult? EnsureDatabaseAvailable()
    {
        if (storeState.DatabaseAvailable)
        {
            return null;
        }

        return StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            message = "Inventory endpoints require the SQL Server database. The API is currently running with in-memory auth fallback only."
        });
    }
}
