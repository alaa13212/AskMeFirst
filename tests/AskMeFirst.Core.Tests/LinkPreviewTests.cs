using AskMeFirst.Core.Audit;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Inventory;
using AskMeFirst.Core.Routing;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class LinkPreviewTests
{
    private static readonly AppConfig Config = TestConfig.WithRules(
        new Rule { Name = "a", When = new RuleWhen { UrlMatchesAny = ["a.com"] }, Then = new RuleThen { Browser = "chrome" } },
        new Rule { Name = "gone", When = new RuleWhen { UrlMatchesAny = ["b.com"] }, Then = new RuleThen { Browser = "gone" } });

    [Theory]
    [InlineData("https://a.com/?utm_source=x", "a", "chrome")]
    [InlineData("https://b.com/?utm_source=x", "gone", null)]
    [InlineData("https://c.com/?utm_source=x", null, null)]
    public void Run_ReportsRuleBrowserAndCleanLink(string url, string? rule, string? browser)
    {
        FakeInventory inventory = new() { Browsers = { TestBrowser.Make("chrome", "Chrome", "/chrome") } };

        LinkPreview preview = LinkPreview.Run(new Uri(url), Config, inventory, new FakeProfileDetector(), new FakeLogger());

        Assert.Equal(rule, preview.Rule?.Name);
        Assert.Equal(browser, preview.Browser?.Id);
        Assert.Equal("", preview.FinalUrl.Query);
    }

    [Fact]
    public void Suggestion_NeedsRepeatedConsistentPicksWithoutARule()
    {
        List<RecentPickEntry> picks =
        [
            .. Picks("https://figma.com/x", "chrome", 3),
            .. Picks("https://mixed.com/", "chrome", 3), .. Picks("https://mixed.com/", "firefox", 1),
            .. Picks("https://a.com/", "chrome", 5),
            .. Picks("https://rare.com/", "chrome", 2),
        ];

        RuleSuggestion? suggestion = RuleSuggestion.Find(picks, Config);

        Assert.Equal(new RuleSuggestion("figma.com", "chrome", null, 3), suggestion);
        Assert.Null(RuleSuggestion.Find(picks, Config with { DismissedSuggestions = ["figma.com"] }));
    }

    [Fact]
    public void ConfiguredInventory_AddsAppsAndRenamesDetectedOnes()
    {
        FakeInventory detected = new() { Browsers = { TestBrowser.Make("chrome", "Chrome", "/chrome") } };
        ConfiguredBrowserInventory inventory = new(detected,
        [
            new BrowserSpec { Id = "chrome", DisplayName = "Main" },
            new BrowserSpec { Id = "tor", DisplayName = "Tor", Executable = "/tor" },
            new BrowserSpec { Id = "missing", DisplayName = "Missing" },
        ]);

        Assert.Equal(["Main", "Tor"], inventory.Discover().Select(b => b.DisplayName));
        Assert.Equal("/chrome", inventory.FindById("chrome")?.ExecutablePath);
    }

    private static IEnumerable<RecentPickEntry> Picks(string url, string browser, int count) =>
        Enumerable.Repeat(new RecentPickEntry(DateTimeOffset.UnixEpoch, new Uri(url), browser, null, false), count);
}
