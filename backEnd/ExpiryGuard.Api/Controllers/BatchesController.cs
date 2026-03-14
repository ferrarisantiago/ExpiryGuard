using System.Security.Claims;
using ExpiryGuard.Api.Auth;
using ExpiryGuard.Api.Contracts.Batches;
using ExpiryGuard.Api.Data;
using ExpiryGuard.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExpiryGuard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class BatchesController(ExpiryGuardDbContext dbContext, AuthStoreState storeState) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BatchResponse>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var query = dbContext.Batches
            .AsNoTracking()
            .Include(x => x.Product)
            .ThenInclude(x => x.Supplier)
            .OrderBy(x => x.ExpirationDate)
            .ThenBy(x => x.BatchNumber)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.BatchNumber, pattern) ||
                EF.Functions.Like(x.Product.Name, pattern) ||
                EF.Functions.Like(x.Product.Supplier.Name, pattern));
        }

        var batches = await query
            .Select(x => new BatchResponse(
                x.Id,
                x.ProductId,
                x.Product.Name,
                x.Product.Supplier.Name,
                x.BatchNumber,
                x.ManufactureDate,
                x.ExpirationDate,
                x.Quantity,
                x.UnitCost))
            .ToListAsync(cancellationToken);

        return Ok(batches);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BatchResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var batch = await dbContext.Batches
            .AsNoTracking()
            .Include(x => x.Product)
            .ThenInclude(x => x.Supplier)
            .Where(x => x.Id == id)
            .Select(x => new BatchResponse(
                x.Id,
                x.ProductId,
                x.Product.Name,
                x.Product.Supplier.Name,
                x.BatchNumber,
                x.ManufactureDate,
                x.ExpirationDate,
                x.Quantity,
                x.UnitCost))
            .SingleOrDefaultAsync(cancellationToken);

        return batch is null ? NotFound() : Ok(batch);
    }

    [HttpGet("{id:guid}/movements")]
    public async Task<ActionResult<IReadOnlyList<StockMovementResponse>>> GetMovements(Guid id, CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var batchExists = await dbContext.Batches.AnyAsync(x => x.Id == id, cancellationToken);

        if (!batchExists)
        {
            return NotFound();
        }

        var movements = await dbContext.StockMovements
            .AsNoTracking()
            .Where(x => x.BatchId == id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new StockMovementResponse(
                x.Id,
                x.BatchId,
                x.MovementType,
                x.Quantity,
                x.CreatedAtUtc,
                x.CreatedBy,
                x.Notes))
            .ToListAsync(cancellationToken);

        return Ok(movements);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public async Task<ActionResult<BatchResponse>> Create(
        BatchUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var product = await dbContext.Products
            .AsNoTracking()
            .Include(x => x.Supplier)
            .SingleOrDefaultAsync(x => x.Id == request.ProductId, cancellationToken);

        if (product is null)
        {
            return InvalidSelection(nameof(request.ProductId), "The selected product does not exist.");
        }

        if (!product.IsActive)
        {
            return InvalidSelection(nameof(request.ProductId), "Only active products can receive new batches.");
        }

        var now = DateTime.UtcNow;
        var batch = new Batch
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            BatchNumber = request.BatchNumber.Trim(),
            ManufactureDate = request.ManufactureDate,
            ExpirationDate = request.ExpirationDate,
            Quantity = request.Quantity,
            UnitCost = decimal.Round(request.UnitCost, 2, MidpointRounding.AwayFromZero),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        dbContext.Batches.Add(batch);
        if (batch.Quantity > 0)
        {
            dbContext.StockMovements.Add(CreateMovement(
                batch.Id,
                StockMovementTypes.Received,
                batch.Quantity,
                GetActorName(),
                "Initial stock received when the batch was created."));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = batch.Id }, MapBatch(batch, product.Name, product.Supplier.Name));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public async Task<ActionResult<BatchResponse>> Update(
        Guid id,
        BatchUpsertRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var batch = await dbContext.Batches.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound();
        }

        var product = await dbContext.Products
            .AsNoTracking()
            .Include(x => x.Supplier)
            .SingleOrDefaultAsync(x => x.Id == request.ProductId, cancellationToken);

        if (product is null)
        {
            return InvalidSelection(nameof(request.ProductId), "The selected product does not exist.");
        }

        if (!product.IsActive && batch.ProductId != request.ProductId)
        {
            return InvalidSelection(nameof(request.ProductId), "Only active products can receive new batches.");
        }

        var previousQuantity = batch.Quantity;
        batch.ProductId = request.ProductId;
        batch.BatchNumber = request.BatchNumber.Trim();
        batch.ManufactureDate = request.ManufactureDate;
        batch.ExpirationDate = request.ExpirationDate;
        batch.Quantity = request.Quantity;
        batch.UnitCost = decimal.Round(request.UnitCost, 2, MidpointRounding.AwayFromZero);
        batch.UpdatedAtUtc = DateTime.UtcNow;

        var quantityDelta = batch.Quantity - previousQuantity;

        if (quantityDelta != 0)
        {
            dbContext.StockMovements.Add(CreateMovement(
                batch.Id,
                StockMovementTypes.ManualAdjustment,
                quantityDelta,
                GetActorName(),
                $"Quantity updated from {previousQuantity} to {batch.Quantity} in batch maintenance."));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(MapBatch(batch, product.Name, product.Supplier.Name));
    }

    [HttpPost("{id:guid}/adjust-stock")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public async Task<ActionResult<BatchResponse>> AdjustStock(
        Guid id,
        StockAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        if (request.Quantity == 0)
        {
            return InvalidSelection(nameof(request.Quantity), "Adjustment quantity must be greater than or less than zero.");
        }

        var batch = await dbContext.Batches
            .Include(x => x.Product)
            .ThenInclude(x => x.Supplier)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound();
        }

        var nextQuantity = batch.Quantity + request.Quantity;

        if (nextQuantity < 0)
        {
            return InvalidSelection(nameof(request.Quantity), "Adjustment would reduce stock below zero.");
        }

        batch.Quantity = nextQuantity;
        batch.UpdatedAtUtc = DateTime.UtcNow;

        dbContext.StockMovements.Add(CreateMovement(
            batch.Id,
            StockMovementTypes.ManualAdjustment,
            request.Quantity,
            GetActorName(),
            NormalizeNotes(request.Notes)));

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(MapBatch(batch, batch.Product.Name, batch.Product.Supplier.Name));
    }

    [HttpPost("{id:guid}/discard")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.InventoryManager}")]
    public async Task<ActionResult<BatchResponse>> Discard(
        Guid id,
        StockDiscardRequest request,
        CancellationToken cancellationToken)
    {
        var unavailable = EnsureDatabaseAvailable();

        if (unavailable is not null)
        {
            return unavailable;
        }

        var batch = await dbContext.Batches
            .Include(x => x.Product)
            .ThenInclude(x => x.Supplier)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound();
        }

        if (request.Quantity > batch.Quantity)
        {
            return InvalidSelection(nameof(request.Quantity), "Discard quantity cannot exceed the current stock.");
        }

        batch.Quantity -= request.Quantity;
        batch.UpdatedAtUtc = DateTime.UtcNow;

        dbContext.StockMovements.Add(CreateMovement(
            batch.Id,
            StockMovementTypes.Discarded,
            request.Quantity,
            GetActorName(),
            NormalizeNotes(request.Notes)));

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(MapBatch(batch, batch.Product.Name, batch.Product.Supplier.Name));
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

        var batch = await dbContext.Batches.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (batch is null)
        {
            return NotFound();
        }

        batch.IsDeleted = true;
        batch.DeletedAtUtc = DateTime.UtcNow;
        batch.UpdatedAtUtc = batch.DeletedAtUtc.Value;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static BatchResponse MapBatch(Batch batch, string productName, string supplierName)
    {
        return new BatchResponse(
            batch.Id,
            batch.ProductId,
            productName,
            supplierName,
            batch.BatchNumber,
            batch.ManufactureDate,
            batch.ExpirationDate,
            batch.Quantity,
            batch.UnitCost);
    }

    private static StockMovement CreateMovement(
        Guid batchId,
        string movementType,
        int quantity,
        string createdBy,
        string? notes)
    {
        return new StockMovement
        {
            Id = Guid.NewGuid(),
            BatchId = batchId,
            MovementType = movementType,
            Quantity = quantity,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedBy = createdBy,
            Notes = notes
        };
    }

    private string GetActorName()
    {
        return User.FindFirstValue(ClaimTypesProvider.Name)
            ?? User.FindFirstValue(ClaimTypes.Email)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "System";
    }

    private static string? NormalizeNotes(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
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
