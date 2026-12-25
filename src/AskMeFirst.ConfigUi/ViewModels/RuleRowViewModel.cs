using AskMeFirst.Core.Config;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class RuleRowViewModel : ReorderableRow
{
    private readonly RulesPageViewModel _page;
    private Destination _destination = Destination.AskMe;

    public RuleRowViewModel(RulesPageViewModel page, Rule rule, DestinationCatalog catalog)
    {
        _page = page;
        Rule = rule;
        Show(rule, catalog);
    }

    public Rule Rule { get; private set; }

    [ObservableProperty]
    public partial string Pattern { get; private set; } = "";

    [ObservableProperty]
    public partial string Description { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<Destination> Options { get; private set; } = [];

    /// <summary>Whether the tested link is caught by this rule.</summary>
    [ObservableProperty]
    public partial bool IsHit { get; set; }

    /// <summary>Whether the tested link is caught by something else.</summary>
    [ObservableProperty]
    public partial bool IsPassed { get; set; }

    public Destination? Destination
    {
        get => _destination;
        set
        {
            if (value is not null && value != _destination)
            {
                _destination = value;
                _page.ChangeDestination(this, value);
            }
        }
    }

    public void Show(Rule rule, DestinationCatalog catalog)
    {
        Rule = rule;
        RulePattern pattern = RulePattern.From(rule.When);
        Pattern = pattern.Kind == RulePatternKind.Everything ? _page.Window.LabelOf(pattern) : pattern.Text;
        Description = Describe(rule, pattern);

        Destination destination = catalog.ForRule(rule.Then);
        if (!catalog.Choices.Contains(destination))
        {
            Options = [destination, .. catalog.Choices];
        }
        else if (!ReferenceEquals(Options, catalog.Choices))
        {
            Options = catalog.Choices;
        }
        _destination = destination;
        OnPropertyChanged(nameof(Destination));
    }

    [RelayCommand]
    private void Edit() => _page.Edit(this);

    [RelayCommand]
    private void MoveUp() => _page.Shift(this, -1);

    [RelayCommand]
    private void MoveDown() => _page.Shift(this, 1);

    [RelayCommand]
    private void Delete() => _page.Delete(this);

    private string Describe(Rule rule, RulePattern pattern)
    {
        string text = pattern.Kind switch
        {
            _ when rule.Origin == RuleOrigin.Remember => "Remembered from the picker",
            RulePatternKind.Site when pattern.IncludeSubdomains => "Site and subdomains",
            RulePatternKind.Site => "Only this exact site",
            RulePatternKind.PartOfSite => "Only this part of the site",
            RulePatternKind.Regex => "Regex",
            RulePatternKind.Everything => "Any site",
            _ => "Written in the config file",
        };
        if (pattern.FromApp is not null && pattern.Kind != RulePatternKind.Everything)
        {
            text += $", only from {_page.Window.TitleOf(pattern.FromApp)}";
        }
        return rule.Then.Private ? text + ", private window" : text;
    }
}
