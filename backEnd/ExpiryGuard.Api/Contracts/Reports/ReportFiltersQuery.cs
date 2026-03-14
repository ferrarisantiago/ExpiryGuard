using System.ComponentModel.DataAnnotations;

namespace ExpiryGuard.Api.Contracts.Reports;

public sealed class ReportFiltersQuery : IValidatableObject
{
    public string Timeframe { get; init; } = ReportTimeframes.Next30Days;
    public DateOnly? StartDate { get; init; }
    public DateOnly? EndDate { get; init; }

    [StringLength(120)]
    public string? Category { get; init; }

    public Guid? SupplierId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ReportTimeframes.IsSupported(Timeframe))
        {
            yield return new ValidationResult(
                "Timeframe must be next7, next30, or custom.",
                [nameof(Timeframe)]);
        }

        if (string.Equals(Timeframe, ReportTimeframes.CustomRange, StringComparison.OrdinalIgnoreCase))
        {
            if (StartDate is null || EndDate is null)
            {
                yield return new ValidationResult(
                    "Custom range requires both startDate and endDate.",
                    [nameof(StartDate), nameof(EndDate)]);
            }
            else if (EndDate < StartDate)
            {
                yield return new ValidationResult(
                    "End date must be the same as or later than the start date.",
                    [nameof(EndDate)]);
            }
        }
    }
}
