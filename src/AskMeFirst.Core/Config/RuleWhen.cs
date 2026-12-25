namespace AskMeFirst.Core.Config;

public sealed record RuleWhen
{
    public IReadOnlyList<string>? UrlMatchesAny { get; set; }

    public IReadOnlyList<string>? UrlMatchesAll { get; set; }

    public string? UrlRegex { get; set; }

    public IReadOnlyList<string>? SchemeIn { get; set; }

    /// <summary>The program the link was clicked in, such as "slack".</summary>
    public string? FromApp { get; set; }
}
