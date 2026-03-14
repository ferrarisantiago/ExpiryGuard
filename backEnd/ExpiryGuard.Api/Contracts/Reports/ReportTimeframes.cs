namespace ExpiryGuard.Api.Contracts.Reports;

public static class ReportTimeframes
{
    public const string Next7Days = "next7";
    public const string Next30Days = "next30";
    public const string CustomRange = "custom";

    public static bool IsSupported(string? value)
    {
        return string.Equals(value, Next7Days, StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, Next30Days, StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, CustomRange, StringComparison.OrdinalIgnoreCase);
    }
}
