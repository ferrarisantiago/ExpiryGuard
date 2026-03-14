namespace ExpiryGuard.Api.Models;

public static class StockMovementTypes
{
    public const string Received = "Received";
    public const string ManualAdjustment = "ManualAdjustment";
    public const string Discarded = "Discarded";
    public const string Consumed = "Consumed";

    public static readonly string[] All =
    [
        Received,
        ManualAdjustment,
        Discarded,
        Consumed
    ];
}
