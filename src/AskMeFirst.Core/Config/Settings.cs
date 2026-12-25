namespace AskMeFirst.Core.Config;

public sealed record Settings
{
    public bool StripTracking { get; set; } = true;

    public bool Unshorten { get; set; } = true;

    public TimeSpan InventoryCacheTtl { get; set; } = TimeSpan.FromHours(24);
}