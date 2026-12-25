namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>What happens to a tested link.</summary>
public sealed record LinkTestResult(Uri Url, string Headline, Destination Destination, IReadOnlyList<LinkSegment> Link);
