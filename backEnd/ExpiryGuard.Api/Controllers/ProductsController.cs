using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Contracts.Products;
using ExpiryGuard.Api.Data;
using ExpiryGuard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class ProductsController(ExpiryGuardDbContext dbContext, AuthStoreState storeState) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductResponse>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var query = dbContext.Products
            .AsNoTracking()
            .Include(x => x.Supplier)
            .OrderBy(x => x.Name)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.Name, pattern) ||
                EF.Functions.Like(x.Category, pattern) ||
                EF.Functions.Like(x.Supplier.Name, pattern));
        }

        var products = await query
            .Select(x => new ProductResponse(
                x.Id,
                x.Name,
                x.Category,
                x.SupplierId,
                x.Supplier.Name,
                x.UnitPrice,
                x.ShelfLifeDays,
                x.IsActive))
            .ToListAsync(cancellationToken);

        return Ok(products);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var product = await dbContext.Products
            .AsNoTracking()
            .Include(x => x.Supplier)
            .Where(x => x.Id == id)
            .Select(x => new ProductResponse(
                x.Id,
                x.Name,
                x.Category,
                x.SupplierId,
                x.Supplier.Name,
                x.UnitPrice,
                x.ShelfLifeDays,
                x.IsActive))
            .SingleOrDefaultAsync(cancellationToken);

        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("{id:guid}/fifo-recommendation")]
    public async Task<ActionResult<FifoRecommendationResponse>> GetFifoRecommendation(Guid id, CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var product = await dbContext.Products
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id,
                x.Name
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        var recommendedBatches = await dbContext.Batches
            .AsNoTracking()
            .Where(x => x.ProductId == id && x.Quantity > 0)
            .OrderBy(x => x.ExpirationDate)
            .ThenBy(x => x.ManufactureDate)
            .ThenBy(x => x.BatchNumber)
            .Select(x => new
            {
                x.Id,
                x.BatchNumber,
                x.ManufactureDate,
                x.ExpirationDate,
                x.Quantity
            })
            .ToListAsync(cancellationToken);

        var batches = recommendedBatches
            .Select((batch, index) => new FifoRecommendationBatchResponse(
                batch.Id,
                batch.BatchNumber,
                batch.ManufactureDate,
                batch.ExpirationDate,
                batch.Quantity,
                index + 1,
                index == 0))
            .ToList();

        return Ok(new FifoRecommendationResponse(product.Id, product.Name, batches));
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public async Task<ActionResult<ProductResponse>> Create(
        ProductUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var supplier = await dbContext.Suppliers
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.SupplierId, cancellationToken);

        if (supplier is null)
        {
            return InvalidSelection(nameof(request.SupplierId), "The selected supplier does not exist.");
        }

        var now = DateTime.UtcNow;
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            SupplierId = request.SupplierId,
            UnitPrice = decimal.Round(request.UnitPrice, 2, MidpointRounding.AwayFromZero),
            ShelfLifeDays = request.ShelfLifeDays,
            IsActive = request.IsActive,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, MapProduct(product, supplier.Name));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public async Task<ActionResult<ProductResponse>> Update(
        Guid id,
        ProductUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var product = await dbContext.Products.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        var supplier = await dbContext.Suppliers
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.SupplierId, cancellationToken);

        if (supplier is null)
        {
            return InvalidSelection(nameof(request.SupplierId), "The selected supplier does not exist.");
        }

        product.Name = request.Name.Trim();
        product.Category = request.Category.Trim();
        product.SupplierId = request.SupplierId;
        product.UnitPrice = decimal.Round(request.UnitPrice, 2, MidpointRounding.AwayFromZero);
        product.ShelfLifeDays = request.ShelfLifeDays;
        product.IsActive = request.IsActive;
        product.UpdatedAtUtc = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(MapProduct(product, supplier.Name));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var product = await dbContext.Products.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        var hasBatches = await dbContext.Batches.AnyAsync(x => x.ProductId == id, cancellationToken);

        if (hasBatches)
        {
            return Conflict(new { message = "Products with active batches cannot be deleted." });
        }

        product.IsDeleted = true;
        product.IsActive = false;
        product.DeletedAtUtc = DateTime.UtcNow;
        product.UpdatedAtUtc = product.DeletedAtUtc.Value;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static ProductResponse MapProduct(Product product, string supplierName)
    {
        return new ProductResponse(
            product.Id,
            product.Name,
            product.Category,
            product.SupplierId,
            supplierName,
            product.UnitPrice,
            product.ShelfLifeDays,
            product.IsActive);
    }

    private ActionResult InvalidSelection(string key, string message)
    {
        ModelState.AddModelError(key, message);
        return ValidationProblem(ModelState);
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
