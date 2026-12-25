namespace AskMeFirst.Core.Config;

public sealed record AppConfig
{
    public Settings Settings { get; set; } = new();

    public IReadOnlyList<BrowserSpec> Browsers { get; set; } = [];

    public IReadOnlyList<ProfileSpec> Profiles { get; set; } = [];

    public IReadOnlyList<PickerItem> Picker { get; set; } = [];

    public IReadOnlyList<Rule> Rules { get; set; } = [];

    public IReadOnlyList<string> TrackingParamsExtra { get; set; } = [];

    public bool TrackingParamsOverride { get; set; }

    public IReadOnlyList<string> UnshortenDomainsExtra { get; set; } = [];

    public bool UnshortenDomainsOverride { get; set; }

    public IReadOnlyList<string> DismissedSuggestions { get; set; } = [];
}