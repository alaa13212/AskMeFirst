namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>What happens to a tested link.</summary>
/// <param name="FromApps">Where the link opens from apps that have their own rule, or null.</param>
public sealed record LinkTestResult(
    Uri Url, string Headline, Destination Destination, IReadOnlyList<LinkSegment> Link, string? FromApps);
