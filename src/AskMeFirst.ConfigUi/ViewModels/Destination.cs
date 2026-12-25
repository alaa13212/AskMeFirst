using AskMeFirst.Core.Launch;
using AskMeFirst.Core.Models;
using Avalonia.Media.Imaging;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>A browser or browser profile that links can open in, or asking when there is no browser id.</summary>
public sealed class Destination(
    string? browserId,
    Browser? browser,
    BrowserProfile? profile,
    string title,
    string? subtitle = null,
    Bitmap? icon = null)
{
    public static Destination AskMe { get; } = new(null, null, null, "Ask me");

    public string? BrowserId => browserId;

    /// <summary>The installed browser, or null when asking or when it is not installed.</summary>
    public Browser? Browser => browser;

    public BrowserProfile? Profile => profile;

    public string Title => title;

    public string? Subtitle => subtitle;

    public Bitmap? Icon => icon;

    public bool HasIcon => icon is not null;

    public bool SupportsPrivate => browser is not null and not { LaunchStrategy: DefaultLaunchStrategy };

    public override string ToString() => subtitle is null ? title : $"{title}, {subtitle}";
}
