using AskMeFirst.ConfigUi.ViewModels;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Config;
using Avalonia.Headless.XUnit;
using Xunit;

namespace AskMeFirst.ConfigUi.Tests;

public sealed class ConfigWindowViewModelTests : IDisposable
{
    private readonly FakeSystem _system = SampleData.System();

    public void Dispose() => _system.Dispose();

    [AvaloniaFact]
    public void Rules_ShowPatternAndDestination()
    {
        ConfigWindowViewModel window = _system.Open();

        Assert.Equal(
            ["github.com/client > Client", "github.com > Work", "youtube.com > Personal"],
            window.Rules.Rows.Select(r => $"{r.Pattern} > {r.Destination!.Title}"));
        Assert.Same(Destination.AskMe, window.Rules.CatchAll);
        Assert.Null(window.ConfigProblem);
    }

    [AvaloniaFact]
    public void ChangingDestination_IsSaved_AndKeepsTheRow()
    {
        ConfigWindowViewModel window = _system.Open();
        RuleRowViewModel row = window.Rules.Rows[1];

        row.Destination = window.Catalog.Find("chrome", "Profile 2");

        Rule saved = _system.Saved.Rules[1];
        ProfileSpec profile = Assert.Single(_system.Saved.Profiles, p => p.Id == saved.Then.ProfileId);
        Assert.Equal(("chrome", "Profile 2"), (saved.Then.Browser, profile.Directory));
        Assert.Same(row, window.Rules.Rows[1]);
        Assert.Equal("Testing", row.Destination!.Title);
    }

    [AvaloniaFact]
    public void CatchAll_CanBeSetAndTurnedBackToAsking()
    {
        ConfigWindowViewModel window = _system.Open();

        window.Rules.CatchAll = window.Catalog.Choices[0];
        Assert.Equal(4, _system.Saved.Rules.Count);
        Assert.Equal(3, window.Rules.Rows.Count);

        window.Rules.CatchAll = Destination.AskMe;
        Assert.Equal(3, _system.Saved.Rules.Count);
    }

    [AvaloniaFact]
    public void Delete_CanBeUndone()
    {
        ConfigWindowViewModel window = _system.Open();

        window.Rules.Rows[0].DeleteCommand.Execute(null);
        Assert.Equal(2, window.Rules.Rows.Count);

        window.Notice!.Undo!.Execute(null);
        Assert.Equal("github.com/client", window.Rules.Rows[0].Pattern);
        Assert.Equal(3, _system.Saved.Rules.Count);
        Assert.Null(window.Notice);
    }

    [AvaloniaFact]
    public void MoveDown_ChangesWhichRuleWins()
    {
        ConfigWindowViewModel window = _system.Open();
        window.Rules.LinkText = "github.com/client/app";
        Assert.Equal("Opens in Client", window.Rules.Test!.Headline);

        window.Rules.Rows[0].MoveDownCommand.Execute(null);

        Assert.Equal("Opens in Work", window.Rules.Test!.Headline);
        Assert.Equal(["github.com", "github.com/client", "youtube.com"], _system.Saved.Rules.Select(r => r.Name));
    }

    [AvaloniaFact]
    public void TestingALink_MarksTheRuleAndTheRemovedParts()
    {
        ConfigWindowViewModel window = _system.Open();

        window.Rules.LinkText = "https://github.com/client/app?tab=1&utm_source=mail#top";

        Assert.Equal([true, false, false], window.Rules.Rows.Select(r => r.IsHit));
        Assert.True(window.Rules.IsCatchAllPassed);
        Assert.Equal(
            [new LinkSegment("github.com/client/app", false), new("?tab=1", false), new("&utm_source=mail", true), new("#top", false)],
            window.Rules.Test!.Link);

        window.Rules.OpenTestedCommand.Execute(null);
        Assert.Contains("https://github.com/client/app?tab=1&utm_source=mail#top", _system.Opened);

        window.Rules.LinkText = "other.example";
        Assert.True(window.Rules.IsCatchAllHit);
        window.Rules.LinkText = "not a link";
        Assert.True(window.Rules.IsNotALink);
        Assert.False(window.Rules.HasTest);
    }

    [AvaloniaFact]
    public void Suggestion_BecomesARule()
    {
        ConfigWindowViewModel window = _system.Open();
        Assert.Equal("You picked Work for figma.com 6 times.", window.Rules.SuggestionText);

        window.Rules.AcceptSuggestionCommand.Execute(null);

        Assert.False(window.Rules.HasSuggestion);
        Assert.Contains(window.Rules.Rows, r => r.Pattern == "figma.com" && r.Destination!.Title == "Work");
    }

    [AvaloniaFact]
    public void Suggestion_StaysDismissed()
    {
        _system.Open().Rules.DismissSuggestionCommand.Execute(null);

        Assert.False(_system.Open().Rules.HasSuggestion);
    }

    [AvaloniaFact]
    public void Editor_AddsARule()
    {
        ConfigWindowViewModel window = _system.Open();
        window.Rules.AddRuleCommand.Execute(null);
        RuleEditorViewModel editor = window.Editor!;

        editor.SaveCommand.Execute(null);
        Assert.True(editor.HasError);
        editor.Text = "github.com";
        editor.SaveCommand.Execute(null);
        Assert.Equal("There is already a rule for github.com.", editor.Error);

        editor.IsPartOfSite = true;
        editor.Text = "https://github.com/client/app/";
        Assert.StartsWith("Catches 2 of your recent links", editor.Caught, StringComparison.Ordinal);
        editor.Destination = window.Catalog.Find("firefox", "ff-personal");
        editor.IsPrivate = true;
        editor.TrackingIndex = 2;
        editor.SaveCommand.Execute(null);

        Assert.Null(window.Editor);
        Rule saved = Assert.Single(_system.Saved.Rules, r => r.Name == "github.com/client/app");
        Assert.Equal(new RuleThen { Browser = "firefox", ProfileId = "personal", Private = true, StripTracking = false }, saved.Then);
    }

    [AvaloniaFact]
    public void Editor_LimitsARuleToAnApp()
    {
        _system.AddPicks("https://example.com/a", "chrome", "Profile 1", count: 2, fromApp: "slack");
        ConfigWindowViewModel window = _system.Open();
        window.Rules.AddRuleCommand.Execute(null);
        RuleEditorViewModel editor = window.Editor!;

        editor.IsAnySite = true;
        editor.SaveCommand.Execute(null);
        Assert.StartsWith("Choose an app.", editor.Error, StringComparison.Ordinal);
        editor.App = Assert.Single(editor.Apps, a => a.Title == "Slack");
        Assert.StartsWith("Catches 2 of your recent links", editor.Caught, StringComparison.Ordinal);
        editor.Destination = window.Catalog.Find("chrome", "Profile 1");
        editor.SaveCommand.Execute(null);

        Assert.Equal("slack", _system.Saved.Rules[0].When.FromApp);
        Assert.Equal("Any link from Slack", window.Rules.Rows[0].Pattern);
        Assert.Equal(Destination.AskMe, window.Rules.CatchAll);
        window.Rules.LinkText = "https://github.com/dotnet";
        Assert.Equal("Opens in Work", window.Rules.Test!.Headline);
        Assert.Equal("From Slack it opens in Client", window.Rules.Test.FromApps);
        Assert.EndsWith("from Slack", window.History.Rows[0].Origin, StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void Editor_AddsAnAppToAnExistingRule()
    {
        ConfigWindowViewModel window = _system.Open();
        window.Rules.Rows[2].EditCommand.Execute(null);

        window.Editor!.App = window.Editor.Apps[^1];
        window.Editor.SaveCommand.Execute(null);

        Assert.Equal("Code", _system.Saved.Rules[2].When.FromApp);
        Assert.Equal("youtube.com", window.Rules.Rows[2].Pattern);
        Assert.Equal("Only this exact site, only from Visual Studio Code", window.Rules.Rows[2].Description);
    }

    [AvaloniaFact]
    public void Editor_SavingWithoutChanges_KeepsTheRule()
    {
        ConfigWindowViewModel window = _system.Open();

        window.Rules.Rows[2].EditCommand.Execute(null);
        window.Editor!.SaveCommand.Execute(null);

        Assert.True(ConfigEdits.Same(SampleData.Config.Rules[2], _system.Saved.Rules[2]));
    }

    [AvaloniaFact]
    public void Browsers_HideRenameAndReorder()
    {
        ConfigWindowViewModel window = _system.Open();
        Assert.Equal(["Testing", "Personal", "Work", "Client"], window.Browsers.Rows.Select(r => r.Destination.Title));
        Assert.Equal(["", "1", "2", "3"], window.Browsers.Rows.Select(r => r.Hotkey));

        window.Browsers.Rows[1].IsShown = false;
        window.Browsers.Rows[3].MoveUpCommand.Execute(null);
        BrowserRowViewModel client = window.Browsers.Rows[2];
        client.RenameCommand.Execute(null);
        client.NewName = "Big client";
        client.ConfirmRenameCommand.Execute(null);

        Assert.Equal(["", "", "1", "2"], window.Browsers.Rows.Select(r => r.Hotkey));
        Assert.Equal("Big client", window.Rules.Rows[0].Destination!.Title);
        Assert.Equal(
            ["Testing", "Personal", "Big client", "Work"],
            _system.Open().Browsers.Rows.Select(r => r.Destination.Title));

        window.Browsers.Rows[3].IsShown = false;
        Assert.False(window.Browsers.Rows[2].CanToggle);
    }

    [AvaloniaFact]
    public void Browsers_AddedAppCanBeRemoved()
    {
        ConfigWindowViewModel window = _system.Open();

        window.Browsers.AddApp("/opt/My Browser");
        BrowserRowViewModel added = Assert.Single(window.Browsers.Rows, r => r.IsAdded);
        Assert.Equal("My Browser", added.Destination.Title);

        window.Browsers.AddApp("/opt/My Browser");
        Assert.Single(_system.Saved.Browsers);

        added.RemoveCommand.Execute(null);
        Assert.Empty(_system.Saved.Browsers);
        Assert.Equal(4, window.Browsers.Rows.Count);
    }

    [AvaloniaFact]
    public void History_SearchesAndMakesRules()
    {
        ConfigWindowViewModel window = _system.Open();
        Assert.Equal(9, window.History.Rows.Count);

        window.History.Search = "client";
        Assert.All(window.History.Rows, r => Assert.True(r.HasRule));
        window.History.Search = "news";
        HistoryRowViewModel row = Assert.Single(window.History.Rows);
        row.MakeRuleCommand.Execute(null);
        window.Editor!.SaveCommand.Execute(null);

        Assert.True(Assert.Single(window.History.Rows).HasRule);
        window.History.Search = "";
        window.History.ClearCommand.Execute(null);
        Assert.Equal("No links yet", window.History.EmptyTitle);
    }

    [AvaloniaFact]
    public void Settings_AreSaved()
    {
        SettingsPageViewModel settings = _system.Open().Settings;

        settings.StripTracking = false;
        settings.Unshorten = false;
        settings.TrackingExtras.RemoveCommand.Execute("si");
        settings.ShortenerExtras.StartAddingCommand.Execute(null);
        settings.ShortenerExtras.NewItem = "https://go.example.com/abc";
        settings.ShortenerExtras.ConfirmAddingCommand.Execute(null);

        AppConfig saved = _system.Saved;
        Assert.False(saved.Settings.StripTracking);
        Assert.False(saved.Settings.Unshorten);
        Assert.Equal(["igshid"], saved.TrackingParamsExtra);
        Assert.Equal(["go.example.com"], saved.UnshortenDomainsExtra);
    }

    [AvaloniaFact]
    public void DefaultBrowser_CanBeTurnedOnAndOff()
    {
        _system.Status = new DefaultBrowserStatus(IsDefault: false, "Firefox");
        DefaultBrowserViewModel status = _system.Open().DefaultBrowser;
        Assert.True(status.IsInactive);

        status.UseCommand.Execute(null);
        Assert.True(status.IsActive);
        status.StopCommand.Execute(null);
        Assert.Equal("Firefox is handling your links", status.StatusText);
    }

    [AvaloniaFact]
    public void Reload_ShowsRulesSavedByThePicker()
    {
        ConfigWindowViewModel window = _system.Open();
        new JsonConfigWriter(_system.ConfigPath, _system).AppendRule(new Rule
        {
            Name = "new.example",
            When = new RuleWhen { UrlMatchesAny = ["new.example"] },
            Then = new RuleThen { Browser = "chrome" },
        });

        window.Reload();

        Assert.Contains(window.Rules.Rows, r => r.Pattern == "new.example");
    }

    [AvaloniaFact]
    public void UnreadableConfig_IsReported_AndLeftAlone()
    {
        File.WriteAllText(_system.ConfigPath, "{ broken");
        ConfigWindowViewModel window = _system.Open();

        Assert.True(window.HasConfigProblem);
        Assert.False(window.CanEdit);
        window.Settings.StripTracking = false;
        Assert.Equal("{ broken", File.ReadAllText(_system.ConfigPath));

        ConfigLoader.WriteAtomic(SampleData.Config, _system.ConfigPath);
        window.Reload();
        Assert.True(window.CanEdit);
        Assert.Equal(3, window.Rules.Rows.Count);
    }

    [AvaloniaFact]
    public void UninstalledBrowser_IsShownAsSuch()
    {
        _system.Installed.RemoveAt(1);

        ConfigWindowViewModel window = _system.Open();
        window.Rules.LinkText = "github.com/client/app";

        Assert.Equal("chrome, not installed", window.Rules.Rows[0].Destination!.ToString());
        Assert.Equal("Asks you, because chrome is not installed", window.Rules.Test!.Headline);
    }
}
