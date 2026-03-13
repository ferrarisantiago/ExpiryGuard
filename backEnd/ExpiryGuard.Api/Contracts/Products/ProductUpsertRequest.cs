using System.ComponentModel.DataAnnotations;

namespace ExpiryGuard.Api.Contracts.Products;

public sealed record ProductUpsertRequest(
    [property: Required, StringLength(200, MinimumLength = 2)] string Name,
    [property: Required, StringLength(120, MinimumLength = 2)] string Category,
    Guid SupplierId,
    decimal UnitPrice,
    int ShelfLifeDays,
    bool IsActive) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SupplierId == Guid.Empty)
        {
            yield return new ValidationResult("A supplier is required.", [nameof(SupplierId)]);
        }

        if (UnitPrice < 0)
        {
            yield return new ValidationResult("Unit price cannot be negative.", [nameof(UnitPrice)]);
        }

        if (ShelfLifeDays <= 0)
        {
            yield return new ValidationResult("Shelf life must be greater than zero.", [nameof(ShelfLifeDays)]);
        }
    }
}
