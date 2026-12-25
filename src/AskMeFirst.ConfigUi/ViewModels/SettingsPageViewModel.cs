using AskMeFirst.Core.Config;
using AskMeFirst.Core.Routing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class SettingsPageViewModel : ObservableObject
{
    private static readonly string[] KnownTrackers = ["utm_source", "fbclid", "gclid"];
    private static readonly string[] KnownShorteners = ["t.co", "bit.ly"];

    private readonly ConfigWindowViewModel _window;
    private bool _stripTracking;
    private bool _unshorten;

    public SettingsPageViewModel(ConfigWindowViewModel window)
    {
        _window = window;
        TrackingExtras = new ExtraItemsViewModel(
            "Also remove",
            "Parameter name",
            text => text.Trim('?', '&').Split('=')[0] is { Length: > 0 } name ? name : null,
            items => window.Apply(c => c with { TrackingParamsExtra = items }));
        ShortenerExtras = new ExtraItemsViewModel(
            "Also check",
            "example.com",
            text => RulePattern.TryParse(RulePatternKind.Site, text, includeSubdomains: false, out RulePattern? site) is null
                ? site!.Text
                : null,
            items => window.Apply(c => c with { UnshortenDomainsExtra = items }));
    }

    public ConfigWindowViewModel Window => _window;

    public ExtraItemsViewModel TrackingExtras { get; }

    public ExtraItemsViewModel ShortenerExtras { get; }

    public string ConfigPath => _window.Services.Store.Path;

    public bool StripTracking
    {
        get => _stripTracking;
        set
        {
            if (SetProperty(ref _stripTracking, value))
            {
                _window.Apply(c => c with { Settings = c.Settings with { StripTracking = value } });
            }
        }
    }

    public bool Unshorten
    {
        get => _unshorten;
        set
        {
            if (SetProperty(ref _unshorten, value))
            {
                _window.Apply(c => c with { Settings = c.Settings with { Unshorten = value } });
            }
        }
    }

    /// <summary>Whether the built-in tracking list applies.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TrackersText))]
    public partial bool HasBuiltInTrackers { get; private set; }

    /// <summary>Whether the built-in short link list applies.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShortenersText))]
    public partial bool HasBuiltInShorteners { get; private set; }

    [ObservableProperty]
    public partial bool AreTrackersExpanded { get; set; }

    [ObservableProperty]
    public partial bool AreShortenersExpanded { get; set; }

    public string TrackersText => HasBuiltInTrackers
        ? string.Join(", ", KnownTrackers) + " and "
        : "Only the parameters below";

    public string TrackersMore { get; } = $"{TrackingStripper.BuiltInParams.Count - KnownTrackers.Length} more";

    public string ShortenersText => HasBuiltInShorteners
        ? string.Join(", ", KnownShorteners) + " and "
        : "Only the sites below, checked when AskMeFirst asks";

    public string ShortenersMore { get; } = $"{BuiltInShortenerDomains.Hosts.Count - KnownShorteners.Length} more";

    public string AllTrackers { get; } = string.Join(", ", TrackingStripper.BuiltInParams.Except(KnownTrackers));

    public string AllShorteners { get; } = string.Join(", ", BuiltInShortenerDomains.Hosts.Except(KnownShorteners));

    public void Refresh()
    {
        AppConfig config = _window.Config;
        SetProperty(ref _stripTracking, config.Settings.StripTracking, nameof(StripTracking));
        SetProperty(ref _unshorten, config.Settings.Unshorten, nameof(Unshorten));
        HasBuiltInTrackers = !config.TrackingParamsOverride;
        HasBuiltInShorteners = !config.UnshortenDomainsOverride;
        TrackingExtras.Items = config.TrackingParamsExtra;
        ShortenerExtras.Items = config.UnshortenDomainsExtra;
    }

    [RelayCommand]
    private void ToggleTrackers() => AreTrackersExpanded = !AreTrackersExpanded;

    [RelayCommand]
    private void ToggleShorteners() => AreShortenersExpanded = !AreShortenersExpanded;
}
