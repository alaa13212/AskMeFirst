using AskMeFirst.ConfigUi.Services;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class ConfigWindowViewModel : ObservableObject
{
    private AppConfig _catalogSource;

    public ConfigWindowViewModel(ConfigUiServices services)
    {
        Services = services;
        _catalogSource = Config;
        Catalog = new DestinationCatalog(Config, services);
        Picks = services.Picks.Read();
        RunningApps = services.SourceApps.Running();
        DefaultBrowser = new DefaultBrowserViewModel(this);
        Rules = new RulesPageViewModel(this);
        Browsers = new BrowsersPageViewModel(this);
        History = new HistoryPageViewModel(this);
        Settings = new SettingsPageViewModel(this);
        ShowEverything();
    }

    public ConfigUiServices Services { get; }

    public AppConfig Config => Services.Store.Current;

    public DestinationCatalog Catalog { get; private set; }

    public IReadOnlyList<RecentPickEntry> Picks { get; private set; }

    public IReadOnlyList<SourceApp> RunningApps { get; private set; }

    public DefaultBrowserViewModel DefaultBrowser { get; }

    public RulesPageViewModel Rules { get; }

    public BrowsersPageViewModel Browsers { get; }

    public HistoryPageViewModel History { get; }

    public SettingsPageViewModel Settings { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRulesPage), nameof(IsBrowsersPage), nameof(IsHistoryPage), nameof(IsSettingsPage))]
    public partial int PageIndex { get; set; }

    public bool IsRulesPage => PageIndex == 0;

    public bool IsBrowsersPage => PageIndex == 1;

    public bool IsHistoryPage => PageIndex == 2;

    public bool IsSettingsPage => PageIndex == 3;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    public partial RuleEditorViewModel? Editor { get; set; }

    public bool IsEditing => Editor is not null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    public partial NoticeViewModel? Notice { get; set; }

    public bool HasNotice => Notice is not null;

    /// <summary>What is wrong with the config file, or null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasConfigProblem))]
    public partial string? ConfigProblem { get; set; }

    public bool HasConfigProblem => ConfigProblem is not null;

    [ObservableProperty]
    public partial bool CanEdit { get; set; } = true;

    /// <summary>Picks up changes made outside the window.</summary>
    public void Reload()
    {
        if (Services.Store.Reload())
        {
            Notice = null;
        }
        Picks = Services.Picks.Read();
        RunningApps = Services.SourceApps.Running();
        ShowEverything();
    }

    /// <summary>Saves an edit and shows the result. Returns whether it was saved.</summary>
    public bool Apply(Func<AppConfig, AppConfig> edit, string? notice = null)
    {
        Services.Store.Reload();
        AppConfig previous = Config;
        string? error = Services.Store.Update(edit);
        if (error is not null)
        {
            Notice = new NoticeViewModel($"This change was not saved. {error}");
        }
        else
        {
            Notice = notice is null ? null : new NoticeViewModel(notice, new RelayCommand(() => Undo(previous)));
        }
        ShowEverything();
        return error is null;
    }

    /// <summary>Discovers browsers and profiles again.</summary>
    public void RebuildCatalog()
    {
        _catalogSource = Config;
        Catalog = new DestinationCatalog(Config, Services);
        ShowEverything();
    }

    /// <summary>Returns an app's display name, or its program name when it is not running.</summary>
    public string TitleOf(string app) =>
        RunningApps.FirstOrDefault(a => SourceApp.SameName(a.Name, app))?.DisplayName ?? app;

    /// <summary>Returns what a pattern catches, in words, with the app's display name.</summary>
    public string LabelOf(RulePattern pattern) =>
        pattern.FromApp is null ? pattern.Label : (pattern with { FromApp = TitleOf(pattern.FromApp) }).Label;

    public void EditRule(Rule? rule, RulePattern? pattern = null, Destination? destination = null) =>
        Editor = new RuleEditorViewModel(this, rule, pattern, destination);

    [RelayCommand]
    private void OpenConfigFile()
    {
        if (!File.Exists(Services.Store.Path) && !Apply(c => c))
        {
            return;
        }
        if (!Services.Opener.OpenFile(Services.Store.Path))
        {
            Notice = new NoticeViewModel($"No app could open {Services.Store.Path}");
        }
    }

    [RelayCommand]
    private void DismissNotice() => Notice = null;

    private void Undo(AppConfig previous)
    {
        if (Services.Store.Reload())
        {
            Notice = new NoticeViewModel("The config file changed in the meantime, so this can't be undone.");
            ShowEverything();
            return;
        }
        Apply(_ => previous);
    }

    private void ShowEverything()
    {
        bool sameBrowsers = ReferenceEquals(_catalogSource.Picker, Config.Picker)
            && ReferenceEquals(_catalogSource.Browsers, Config.Browsers);
        if (!sameBrowsers)
        {
            _catalogSource = Config;
            Catalog = new DestinationCatalog(Config, Services);
        }
        Catalog.UseProfiles(Config.Profiles);

        CanEdit = Services.Store.LoadError is null;
        ConfigProblem = Services.Store.LoadError ?? Validate();
        DefaultBrowser.Refresh();
        Rules.Refresh();
        Browsers.Refresh();
        History.Refresh();
        Settings.Refresh();
    }

    private string? Validate()
    {
        ErrorCollector errors = new();
        _ = ConfigValidator.Validate(Config, errors);
        return errors.FirstError;
    }
}
