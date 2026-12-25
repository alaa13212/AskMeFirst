namespace AskMeFirst.Core.Config;

public sealed record RuleThen
{
    public string Browser { get; set; } = "";

    public string? ProfileId { get; set; }

    public bool Private { get; set; }

    public bool? StripTracking { get; set; }
}