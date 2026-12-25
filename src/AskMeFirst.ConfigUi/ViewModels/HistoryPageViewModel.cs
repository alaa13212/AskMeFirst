using System.Globalization;
using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Routing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class HistoryPageViewModel(ConfigWindowViewModel window) : ObservableObject
{
    private const int MaxRows = 200;

    public ConfigWindowViewModel Window => window;

    [ObservableProperty]
    public partial IReadOnlyList<HistoryRowViewModel> Rows { get; private set; } = [];

    [ObservableProperty]
    public partial string Search { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRows))]
    public partial string? EmptyTitle { get; private set; }

    public bool HasRows => EmptyTitle is null;

    [ObservableProperty]
    public partial bool HasHistory { get; private set; }

    public void Refresh()
    {
        PredicateEvaluator evaluator = new(RoutingDefaults.Matchers());
        DateTimeOffset now = window.Services.Time.GetLocalNow();
        string search = Search.Trim();
        Rows = [.. window.Picks
            .Where(p => p.Url.AbsoluteUri.Contains(search, StringComparison.OrdinalIgnoreCase))
            .Take(MaxRows)
            .Select(p => new HistoryRowViewModel(
                this,
                p.Url,
                DescribeOrigin(p, now),
                window.Catalog.Find(p.BrowserId, p.ProfileId),
                HasRule(p, evaluator)))];
        HasHistory = window.Picks.Count > 0;
        EmptyTitle = Rows.Count > 0 ? null : HasHistory ? "No links match" : "No links yet";
    }

    public void MakeRule(HistoryRowViewModel row) => window.EditRule(
        null,
        new RulePattern(RulePatternKind.Site, RulePattern.SiteOf(row.Url.Host), IncludeSubdomains: true),
        row.Destination);

    [RelayCommand]
    private void Clear()
    {
        try
        {
            window.Services.Picks.Clear();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            window.Notice = new NoticeViewModel($"History was not cleared. {ex.Message}");
        }
        window.Reload();
    }

    partial void OnSearchChanged(string value) => Refresh();

    private bool HasRule(RecentPickEntry pick, PredicateEvaluator evaluator)
    {
        Rule? rule = RuleEngine.FindMatch(
            window.Config.Rules, RoutingContext.Create(pick.Url, pick.Timestamp, fromApp: pick.FromApp), evaluator);
        return rule is not null && !ConfigEdits.IsCatchAll(rule);
    }

    private string DescribeOrigin(RecentPickEntry pick, DateTimeOffset now)
    {
        string time = Describe(TimeZoneInfo.ConvertTime(pick.Timestamp, window.Services.Time.LocalTimeZone), now);
        return pick.FromApp is null ? time : $"{time}, from {window.TitleOf(pick.FromApp)}";
    }

    private static string Describe(DateTimeOffset time, DateTimeOffset now)
    {
        int days = (now.Date - time.Date).Days;
        CultureInfo culture = CultureInfo.CurrentCulture;
        return days switch
        {
            <= 0 => "Today " + time.ToString("t", culture),
            1 => "Yesterday " + time.ToString("t", culture),
            < 7 => time.ToString("dddd", culture),
            _ => time.ToString("d", culture),
        };
    }
}
