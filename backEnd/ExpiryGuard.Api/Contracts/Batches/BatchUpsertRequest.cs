using System.ComponentModel.DataAnnotations;

namespace ExpiryGuard.Api.Contracts.Batches;

public sealed record BatchUpsertRequest(
    Guid ProductId,
    [property: Required, StringLength(80, MinimumLength = 2)] string BatchNumber,
    DateOnly ManufactureDate,
    DateOnly ExpirationDate,
    int Quantity,
    decimal UnitCost) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProductId == Guid.Empty)
        {
            yield return new ValidationResult("A product is required.", [nameof(ProductId)]);
        }

        if (ExpirationDate <= ManufactureDate)
        {
            yield return new ValidationResult(
                "Expiration date must be later than the manufacture date.",
                [nameof(ExpirationDate)]);
        }

        if (Quantity < 0)
        {
            yield return new ValidationResult("Quantity cannot be negative.", [nameof(Quantity)]);
        }

        if (UnitCost < 0)
        {
            yield return new ValidationResult("Unit cost cannot be negative.", [nameof(UnitCost)]);
        }
    }
}
