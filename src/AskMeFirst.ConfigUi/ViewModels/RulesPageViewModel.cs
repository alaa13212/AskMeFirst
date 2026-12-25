using System.Collections.ObjectModel;
using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Routing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class RulesPageViewModel(ConfigWindowViewModel window) : ObservableObject, IReorderable
{
    private DestinationCatalog? _shownCatalog;
    private Destination _catchAll = Destination.AskMe;
    private RuleSuggestion? _suggestion;

    public ConfigWindowViewModel Window => window;

    public ObservableCollection<RuleRowViewModel> Rows { get; } = [];

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    [ObservableProperty]
    public partial string LinkText { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTest), nameof(HasSuggestion))]
    public partial LinkTestResult? Test { get; private set; }

    public bool HasTest => Test is not null;

    /// <summary>Whether text was entered that is not a link.</summary>
    [ObservableProperty]
    public partial bool IsNotALink { get; private set; }

    [ObservableProperty]
    public partial bool IsCatchAllHit { get; private set; }

    [ObservableProperty]
    public partial bool IsCatchAllPassed { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSuggestion))]
    public partial string? SuggestionText { get; private set; }

    public bool HasSuggestion => SuggestionText is not null && !HasTest && window.CanEdit;

    [ObservableProperty]
    public partial IReadOnlyList<Destination> CatchAllOptions { get; private set; } = [];

    /// <summary>Where links without a rule open.</summary>
    public Destination? CatchAll
    {
        get => _catchAll;
        set
        {
            if (value is null || value == _catchAll)
            {
                return;
            }
            _catchAll = value;
            ProfileSpec? profile = value.BrowserId is null ? null : ProfileSpec.For(value.BrowserId, value.Profile);
            window.Apply(c => ConfigEdits.SetCatchAll(c, value.BrowserId, profile));
        }
    }

    public void Refresh()
    {
        DestinationCatalog catalog = window.Catalog;
        if (!ReferenceEquals(_shownCatalog, catalog))
        {
            _shownCatalog = catalog;
            Rows.Clear();
        }

        IReadOnlyList<Rule> ordered = ConfigEdits.InOrder(window.Config.Rules);
        ShowRows([.. ordered.Where(r => !ConfigEdits.IsCatchAll(r))], catalog);
        ShowCatchAll(ordered.FirstOrDefault(ConfigEdits.IsCatchAll), catalog);
        ShowSuggestion(catalog);
        IsEmpty = Rows.Count == 0;
        RunTest();
    }

    public void ChangeDestination(RuleRowViewModel row, Destination destination)
    {
        if (destination.BrowserId is null)
        {
            return;
        }
        Rule rule = row.Rule;
        Rule changed = rule with
        {
            Then = rule.Then with
            {
                Browser = destination.BrowserId,
                ProfileId = null,
                Private = rule.Then.Private && destination.SupportsPrivate,
            },
        };
        window.Apply(c => ConfigEdits.ReplaceRule(
            c, rule, changed, ProfileSpec.For(destination.BrowserId, destination.Profile)));
    }

    public void Edit(RuleRowViewModel row) => window.EditRule(row.Rule);

    public void Delete(RuleRowViewModel row) =>
        window.Apply(c => ConfigEdits.RemoveRule(c, row.Rule), $"Deleted the rule for {window.LabelOf(RulePattern.From(row.Rule.When))}.");

    public void Shift(RuleRowViewModel row, int by)
    {
        int from = Rows.IndexOf(row);
        int to = from + by;
        if (from >= 0 && to >= 0 && to < Rows.Count)
        {
            MoveRow(from, to);
            SaveOrder();
        }
    }

    public void MoveRow(int oldIndex, int newIndex) => Rows.Move(oldIndex, newIndex);

    public void SaveOrder()
    {
        List<Rule> order = [.. Rows.Select(r => r.Rule)];
        window.Apply(c => ConfigEdits.Reorder(c, order));
    }

    [RelayCommand]
    private void AddRule()
    {
        RulePattern? pattern = Test is null
            ? null
            : new RulePattern(RulePatternKind.Site, RulePattern.SiteOf(Test.Url.Host), IncludeSubdomains: true);
        window.EditRule(null, pattern);
    }

    [RelayCommand]
    private void OpenTested()
    {
        if (Test is not null && !window.Services.Opener.OpenLink(Test.Url))
        {
            window.Notice = new NoticeViewModel("The link could not be opened.");
        }
    }

    [RelayCommand]
    private void AcceptSuggestion()
    {
        if (_suggestion is not { } suggestion)
        {
            return;
        }
        Destination destination = window.Catalog.Find(suggestion.BrowserId, suggestion.ProfileDirectory);
        Rule rule = new()
        {
            Name = suggestion.Site,
            When = new RulePattern(RulePatternKind.Site, suggestion.Site, IncludeSubdomains: true).ToWhen(),
            Then = new RuleThen { Browser = suggestion.BrowserId },
        };
        window.Apply(
            c => ConfigEdits.AddRule(c, rule, ProfileSpec.For(suggestion.BrowserId, destination.Profile)),
            $"Links on {suggestion.Site} now open in {destination.Title}.");
    }

    [RelayCommand]
    private void DismissSuggestion()
    {
        if (_suggestion is { } suggestion)
        {
            window.Apply(c => c with { DismissedSuggestions = [.. c.DismissedSuggestions, suggestion.Site] });
        }
    }

    partial void OnLinkTextChanged(string value) => RunTest();

    private void ShowRows(IReadOnlyList<Rule> rules, DestinationCatalog catalog)
    {
        for (int i = 0; i < rules.Count; i++)
        {
            Rule rule = rules[i];
            int existing = IndexOfRow(i, r => ConfigEdits.Same(r.Rule, rule));
            if (existing < 0 && i < Rows.Count && RulePattern.From(Rows[i].Rule.When) == RulePattern.From(rule.When))
            {
                existing = i;
            }
            if (existing < 0)
            {
                Rows.Insert(i, new RuleRowViewModel(this, rule, catalog));
                continue;
            }
            if (existing != i)
            {
                Rows.Move(existing, i);
            }
            Rows[i].Show(rule, catalog);
        }
        while (Rows.Count > rules.Count)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }
    }

    private int IndexOfRow(int start, Predicate<RuleRowViewModel> matches)
    {
        for (int i = start; i < Rows.Count; i++)
        {
            if (matches(Rows[i]))
            {
                return i;
            }
        }
        return -1;
    }

    private void ShowCatchAll(Rule? rule, DestinationCatalog catalog)
    {
        Destination destination = rule is null ? Destination.AskMe : catalog.ForRule(rule.Then);
        List<Destination> options = [Destination.AskMe, .. catalog.Choices];
        if (!options.Contains(destination))
        {
            options.Add(destination);
        }
        if (!options.SequenceEqual(CatchAllOptions))
        {
            CatchAllOptions = options;
        }
        _catchAll = destination;
        OnPropertyChanged(nameof(CatchAll));
    }

    private void ShowSuggestion(DestinationCatalog catalog)
    {
        _suggestion = RuleSuggestion.Find(window.Picks, window.Config);
        Destination? destination = _suggestion is null ? null : catalog.Find(_suggestion.BrowserId, _suggestion.ProfileDirectory);
        SuggestionText = destination?.Browser is null
            ? null
            : $"You picked {destination.Title} for {_suggestion!.Site} {_suggestion.Count} times.";
    }

    private void RunTest()
    {
        Uri? url = ParseLink(LinkText);
        IsNotALink = url is null && !string.IsNullOrWhiteSpace(LinkText);
        LinkPreview? preview = url is null ? null : Preview(url);

        Test = preview is null ? null : Describe(url!, preview);
        foreach (RuleRowViewModel row in Rows)
        {
            row.IsHit = preview?.Rule is not null && ConfigEdits.Same(row.Rule, preview.Rule);
            row.IsPassed = preview is not null && !row.IsHit;
        }
        IsCatchAllHit = preview is not null && (preview.Rule is null || ConfigEdits.IsCatchAll(preview.Rule));
        IsCatchAllPassed = preview is not null && !IsCatchAllHit;
    }

    private LinkTestResult Describe(Uri url, LinkPreview preview)
    {
        IReadOnlyList<LinkSegment> link = LinkSegment.Split(url, preview.FinalUrl, window.Config);
        string? fromApps = DescribeApps(url, preview);
        if (DestinationOf(preview) is { } destination)
        {
            return new LinkTestResult(url, "Opens in " + destination.Title, destination, link, fromApps);
        }
        string headline = preview.Rule is null
            ? "Asks you where to open it"
            : $"Asks you, because {preview.Rule.Then.Browser} is not installed";
        return new LinkTestResult(url, headline, Destination.AskMe, link, fromApps);
    }

    /// <summary>Describes the apps this link opens elsewhere from, one per line.</summary>
    private string? DescribeApps(Uri url, LinkPreview anyApp)
    {
        IEnumerable<string> lines =
            from app in window.Config.Rules.Select(r => RulePattern.From(r.When).FromApp).OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase)
            let preview = Preview(url, app)
            where preview.Rule is not null && !ReferenceEquals(preview.Rule, anyApp.Rule)
            select DestinationOf(preview) is { } destination
                ? $"From {window.TitleOf(app)} it opens in {destination.Title}"
                : $"From {window.TitleOf(app)} it asks you";
        string text = string.Join(Environment.NewLine, lines);
        return text.Length == 0 ? null : text;
    }

    private LinkPreview Preview(Uri url, string? fromApp = null) => LinkPreview.Run(
        url, window.Config, window.Catalog.Inventory, window.Services.Profiles, window.Services.Logger, fromApp);

    private Destination? DestinationOf(LinkPreview preview) => preview.Browser is null
        ? null
        : window.Catalog.Find(preview.Browser.Id, preview.Browser.Profile?.DirectoryName);

    private static Uri? ParseLink(string text)
    {
        string trimmed = text.Trim();
        string absolute = trimmed.Contains("://", StringComparison.Ordinal) ? trimmed : "https://" + trimmed;
        return Uri.TryCreate(absolute, UriKind.Absolute, out Uri? url)
            && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
            && (url.Host.Contains('.') || url.Host == "localhost")
                ? url
                : null;
    }
}
