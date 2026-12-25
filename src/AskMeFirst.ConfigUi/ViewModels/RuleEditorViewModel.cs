using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Routing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>Adds a rule, or edits an existing one.</summary>
public sealed partial class RuleEditorViewModel : ObservableObject
{
    private readonly ConfigWindowViewModel _window;
    private readonly Rule? _original;
    private readonly Destination? _originalDestination;

    public RuleEditorViewModel(ConfigWindowViewModel window, Rule? rule, RulePattern? pattern, Destination? destination)
    {
        _window = window;
        _original = rule;
        DestinationCatalog catalog = window.Catalog;

        RulePattern shown = rule is not null
            ? RulePattern.From(rule.When)
            : pattern ?? new RulePattern(RulePatternKind.Site, "", IncludeSubdomains: true);
        Kind = shown.Kind;
        IncludeSubdomains = shown.IncludeSubdomains || shown.Kind != RulePatternKind.Site;
        Text = shown.Text;

        _originalDestination = rule is null ? null : catalog.ForRule(rule.Then);
        Destination? selected = _originalDestination ?? destination;
        Options = selected is null || catalog.Choices.Contains(selected) ? catalog.Choices : [selected, .. catalog.Choices];
        Destination = selected ?? (Options.Count > 0 ? Options[0] : null);
        IsPrivate = rule?.Then.Private ?? false;
        TrackingIndex = rule?.Then.StripTracking switch
        {
            null => 0,
            true => 1,
            false => 2,
        };
        string setting = window.Config.Settings.StripTracking ? "remove" : "keep";
        TrackingOptions = [$"Use my setting ({setting})", "Always remove", "Always keep"];
        Error = null;
        CountCaught();
    }

    public string Title => IsNew ? "Add rule" : "Edit rule";

    public bool IsNew => _original is null;

    public bool CanDelete => !IsNew;

    public IReadOnlyList<Destination> Options { get; }

    public IReadOnlyList<string> TrackingOptions { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsSite), nameof(IsPartOfSite), nameof(IsRegex), nameof(IsCustom), nameof(IsEditable), nameof(Placeholder))]
    public partial RulePatternKind Kind { get; private set; }

    public bool IsSite
    {
        get => Kind == RulePatternKind.Site;
        set => Choose(RulePatternKind.Site, value);
    }

    public bool IsPartOfSite
    {
        get => Kind == RulePatternKind.PartOfSite;
        set => Choose(RulePatternKind.PartOfSite, value);
    }

    public bool IsRegex
    {
        get => Kind == RulePatternKind.Regex;
        set => Choose(RulePatternKind.Regex, value);
    }

    /// <summary>Whether the conditions can only be changed in the config file.</summary>
    public bool IsCustom => Kind == RulePatternKind.Custom;

    public bool IsEditable => !IsCustom;

    public string Placeholder => Kind switch
    {
        RulePatternKind.PartOfSite => "github.com/your-team",
        RulePatternKind.Regex => @"^https://github\.com/.*/pull/\d+",
        _ => "github.com",
    };

    [ObservableProperty]
    public partial string Text { get; set; } = "";

    [ObservableProperty]
    public partial bool IncludeSubdomains { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBePrivate))]
    public partial Destination? Destination { get; set; }

    public bool CanBePrivate => Destination?.SupportsPrivate == true;

    [ObservableProperty]
    public partial bool IsPrivate { get; set; }

    [ObservableProperty]
    public partial int TrackingIndex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? Error { get; private set; }

    public bool HasError => Error is not null;

    /// <summary>Which recent links the pattern would catch.</summary>
    [ObservableProperty]
    public partial string? Caught { get; private set; }

    [RelayCommand]
    private void Save()
    {
        if (Destination?.BrowserId is not string browserId)
        {
            Error = "Choose where to open these links.";
            return;
        }
        RulePattern? pattern = RulePattern.From(_original?.When ?? new RuleWhen());
        if (!IsCustom)
        {
            Error = RulePattern.TryParse(Kind, Text, IncludeSubdomains, out pattern);
            if (pattern is null)
            {
                return;
            }
            if (_window.Config.Rules.Any(r => RulePattern.From(r.When) == pattern && !IsOriginal(r)))
            {
                Error = $"There is already a rule for {pattern.Text}.";
                return;
            }
        }

        Rule rule = Build(browserId, pattern!);
        ProfileSpec? profile = Destination == _originalDestination ? null : ProfileSpec.For(browserId, Destination.Profile);
        bool saved = _window.Apply(c => _original is null
            ? ConfigEdits.AddRule(c, rule, profile)
            : ConfigEdits.ReplaceRule(c, _original, rule, profile));
        if (saved)
        {
            _window.Editor = null;
            return;
        }
        Error = _window.Notice?.Text;
    }

    [RelayCommand]
    private void Cancel() => _window.Editor = null;

    [RelayCommand]
    private void Delete()
    {
        if (_original is not null
            && _window.Apply(c => ConfigEdits.RemoveRule(c, _original), $"Deleted the rule for {RulePattern.From(_original.When).Text}."))
        {
            _window.Editor = null;
        }
    }

    partial void OnTextChanged(string value) => CountCaught();

    partial void OnKindChanged(RulePatternKind value) => CountCaught();

    partial void OnIncludeSubdomainsChanged(bool value) => CountCaught();

    private void Choose(RulePatternKind kind, bool isChosen)
    {
        if (isChosen)
        {
            Kind = kind;
        }
    }

    private bool IsOriginal(Rule rule) => _original is not null && ConfigEdits.Same(rule, _original);

    private Rule Build(string browserId, RulePattern pattern)
    {
        Rule rule = _original ?? new Rule();
        bool samePattern = _original is not null && RulePattern.From(_original.When) == pattern;
        return rule with
        {
            Name = samePattern ? rule.Name : pattern.Text,
            When = samePattern ? rule.When : pattern.ToWhen(),
            Origin = samePattern ? rule.Origin : RuleOrigin.User,
            Then = rule.Then with
            {
                Browser = browserId,
                ProfileId = Destination == _originalDestination ? rule.Then.ProfileId : null,
                Private = IsPrivate && CanBePrivate,
                StripTracking = TrackingIndex switch
                {
                    1 => true,
                    2 => false,
                    _ => null,
                },
            },
        };
    }

    private void CountCaught()
    {
        Error = null;
        RuleWhen? when = IsCustom ? _original?.When : null;
        if (!IsCustom && RulePattern.TryParse(Kind, Text, IncludeSubdomains, out RulePattern? pattern) is null)
        {
            when = pattern!.ToWhen();
        }
        if (when is null || _window.Picks.Count == 0)
        {
            Caught = null;
            return;
        }

        PredicateEvaluator evaluator = new(RoutingDefaults.Matchers());
        List<RecentPickEntry> caught = [.. _window.Picks.Where(p =>
            evaluator.Matches(when, RoutingContext.Create(p.Url, p.Timestamp)))];
        Caught = caught.Count switch
        {
            0 => "Catches none of your recent links",
            1 => $"Catches 1 of your recent links, {LinkSegment.Display(caught[0].Url)}",
            _ => $"Catches {caught.Count} of your recent links, like {LinkSegment.Display(caught[0].Url)}",
        };
    }
}
