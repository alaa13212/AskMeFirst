namespace AskMeFirst.Core.Config;

public sealed record Settings
{
    public bool StripTracking { get; init; } = true;

    public bool Unshorten { get; init; } = true;

    public TimeSpan InventoryCacheTtl { get; init; } = TimeSpan.FromHours(24);
}