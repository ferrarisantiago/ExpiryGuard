namespace ExpiryGuard.Api.Models;

public sealed class StockMovement
{
    public Guid Id { get; set; }
    public Guid BatchId { get; set; }
    public Batch Batch { get; set; } = null!;
    public string MovementType { get; set; } = StockMovementTypes.Received;
    public int Quantity { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
