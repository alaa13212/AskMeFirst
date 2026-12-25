namespace AskMeFirst.Core.Abstractions;

/// <summary>Whether AskMeFirst receives links, and which app does otherwise. Null means unknown.</summary>
public sealed record DefaultBrowserStatus(bool? IsDefault, string? CurrentApp = null);
