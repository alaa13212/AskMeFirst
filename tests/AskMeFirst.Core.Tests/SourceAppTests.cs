using System.Runtime.Versioning;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;
using AskMeFirst.Core.Routing;
using AskMeFirst.Platforms.MacOs;
using AskMeFirst.Platforms.Windows;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class SourceAppTests
{
    [Theory]
    [InlineData("slack", "Slack", true)]
    [InlineData("Slack.exe", "slack", true)]
    [InlineData("slack.app", "Slack", true)]
    [InlineData("slack", "teams", false)]
    [InlineData("slack", null, false)]
    [InlineData(null, null, true)]
    [InlineData("", "slack", true)]
    public void FromApp_MatchesTheProgramName(string? wanted, string? actual, bool expected)
    {
        RoutingContext context = RoutingContext.Create(
            new Uri("https://example.com"), DateTimeOffset.UnixEpoch, fromApp: actual);

        Assert.Equal(expected, new FromAppMatcher().Matches(new RuleWhen { FromApp = wanted }, context));
    }

    [Fact]
    public void AppRules_GoAheadOfRulesForAnyApp_AndAreNotTheCatchAll()
    {
        AppConfig config = Add(new AppConfig { Rules = [] }, new RuleWhen { UrlMatchesAny = ["github.com"] });
        config = ConfigEdits.SetCatchAll(config, "edge");
        config = Add(config, new RuleWhen { FromApp = "slack" });
        config = Add(config, new RuleWhen { UrlMatchesAny = ["example.com"] });
        config = Add(config, new RuleWhen { FromApp = "slack", UrlMatchesAny = ["*.example.com"] });

        IReadOnlyList<Rule> ordered = ConfigEdits.InOrder(config.Rules);

        Assert.Equal(
            ["*.example.com from slack", "Any link from slack"],
            ordered.Take(2).Select(r => r.When.UrlMatchesAny is null
                ? RulePattern.From(r.When).Label
                : r.When.UrlMatchesAny[0] + " from " + r.When.FromApp));
        Assert.True(ConfigEdits.IsCatchAll(ordered[^1]));
        Assert.Single(ConfigEdits.SetCatchAll(config, null).Rules, r => r.When is { FromApp: "slack", UrlMatchesAny: null });
    }

    [SupportedOSPlatform("windows")]
    [Theory]
    [InlineData(@"C:\Apps\slack.exe", @"C:\Apps\other.exe", @"C:\Apps\slack.exe")]
    [InlineData(@"C:\Windows\RuntimeBroker.exe", @"C:\Apps\teams.exe", @"C:\Apps\teams.exe")]
    [InlineData(@"C:\Windows\explorer.exe", @"C:\Apps\code.exe", @"C:\Apps\code.exe")]
    [InlineData(@"C:\Windows\explorer.exe", @"C:\Windows\explorer.exe", @"C:\Windows\explorer.exe")]
    [InlineData(@"C:\WebView\msedgewebview2.exe|C:\Apps\outlook.exe", null, @"C:\Apps\outlook.exe")]
    [InlineData("", @"C:\Apps\teams.exe", @"C:\Apps\teams.exe")]
    [InlineData("", @"C:\Windows\ApplicationFrameHost.exe", null)]
    [InlineData("", null, null)]
    public void Windows_ChoosesTheStarterThenTheActiveWindow(string ancestors, string? active, string? expected)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(expected, WindowsSourceApps.Choose(ancestors.Split('|', StringSplitOptions.RemoveEmptyEntries), active));
        }
    }

    [Theory]
    [InlineData("/Applications/Slack.app/Contents/MacOS/Slack", "/Applications/Other.app", "/Applications/Slack.app")]
    [InlineData(
        "/Applications/Slack.app/Contents/Frameworks/Slack Helper.app/Contents/MacOS/Slack Helper", null, "/Applications/Slack.app")]
    [InlineData(
        "/usr/bin/open|/bin/zsh|/System/Applications/Utilities/Terminal.app/Contents/MacOS/Terminal",
        "/Applications/Other.app",
        "/System/Applications/Utilities/Terminal.app")]
    [InlineData(
        "/System/Library/CoreServices/CoreServicesUIAgent.app/Contents/MacOS/CoreServicesUIAgent",
        "/Applications/Mail.app",
        "/Applications/Mail.app")]
    [InlineData("", "/Applications/Mail.app", "/Applications/Mail.app")]
    [InlineData("", "/System/Library/CoreServices/loginwindow.app", null)]
    [InlineData("", "/Applications/AskMeFirst.app", null)]
    [InlineData("/Applications/AskMeFirst.app/Contents/MacOS/askmefirst", "/Applications/Mail.app", null)]
    [InlineData("", null, null)]
    public void MacOs_ChoosesTheSenderThenTheActiveApp(string senders, string? active, string? expected)
    {
        Assert.Equal(expected, MacOsSourceApps.Choose(
            senders.Split('|', StringSplitOptions.RemoveEmptyEntries), () => active, "/Applications/AskMeFirst.app"));
    }

    [Fact]
    public void MacOs_ListsOpenAppsByName()
    {
        if (OperatingSystem.IsMacOS())
        {
            IReadOnlyList<SourceApp> apps = new MacOsSourceApps().Running();

            Assert.Contains(apps, a => a.Name == "Finder");
            Assert.All(apps, a => Assert.False(a.DisplayName.Length == 0 || a.DisplayName.EndsWith(".app", StringComparison.Ordinal)));
        }
    }

    [Theory]
    [InlineData("/Applications/Visual Studio Code.app", "Visual Studio Code")]
    [InlineData("/Applications/My.apps/Tool.app/Contents/MacOS/tool", "Tool")]
    [InlineData("/usr/bin/open", null)]
    public void MacOs_NamesTheAppAfterItsBundle(string path, string? expected)
    {
        string? bundle = MacOsAppBundle.Around(path);

        Assert.Equal(expected, bundle is null ? null : MacOsAppBundle.NameOf(bundle));
    }

    private static AppConfig Add(AppConfig config, RuleWhen when) =>
        ConfigEdits.AddRule(config, new Rule { When = when, Then = new RuleThen { Browser = "chrome" } });
}
