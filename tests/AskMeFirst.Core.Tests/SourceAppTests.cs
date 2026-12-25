using System.Runtime.Versioning;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;
using AskMeFirst.Core.Routing;
using AskMeFirst.Platforms.Windows;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class SourceAppTests
{
    [Theory]
    [InlineData("slack", "Slack", true)]
    [InlineData("Slack.exe", "slack", true)]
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

    private static AppConfig Add(AppConfig config, RuleWhen when) =>
        ConfigEdits.AddRule(config, new Rule { When = when, Then = new RuleThen { Browser = "chrome" } });
}
