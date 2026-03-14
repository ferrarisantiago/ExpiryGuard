namespace ExpiryGuard.Api.Models;

public sealed class Batch
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly ManufactureDate { get; set; }
    public DateOnly ExpirationDate { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public BatchAlert? Alert { get; set; }
    public ICollection<StockMovement> StockMovements { get; set; } = [];
}
