namespace ExpiryGuard.Api.Models;

public sealed class BatchAlert
{
    public Guid Id { get; set; }
    public Guid BatchId { get; set; }
    public Batch Batch { get; set; } = null!;
    public string AlertType { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
