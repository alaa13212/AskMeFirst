using AskMeFirst.Core.Config;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class ConfigEditsTests
{
    [Fact]
    public void AddRule_IsPlacedAheadOfBroaderRules()
    {
        AppConfig config = new();
        foreach (RulePattern pattern in new RulePattern[]
        {
            new(RulePatternKind.Site, "google.com", IncludeSubdomains: true),
            new(RulePatternKind.Site, "docs.google.com"),
            new(RulePatternKind.PartOfSite, "docs.google.com/forms"),
        })
        {
            config = ConfigEdits.AddRule(config, Rule(pattern));
        }

        Assert.Equal(["docs.google.com/forms", "docs.google.com", "google.com"], Names(config));
    }

    [Fact]
    public void AddRule_WithACatchAll_StaysAheadOfIt()
    {
        AppConfig config = ConfigEdits.SetCatchAll(new AppConfig(), "chrome");

        config = ConfigEdits.AddRule(config, Rule(new RulePattern(RulePatternKind.Site, "a.com")));

        Assert.Equal(["a.com", "Everything else"], Names(config));
        Assert.Equal(["a.com"], Names(ConfigEdits.SetCatchAll(config, null)));
    }

    [Fact]
    public void Reorder_SetsEvaluationOrder_WhateverThePriorities()
    {
        Rule a = Rule(new(RulePatternKind.Site, "a.com")) with { Priority = 90 };
        Rule b = Rule(new(RulePatternKind.Site, "b.com")) with { Priority = 10 };
        AppConfig config = TestConfig.WithRules(a, b);

        Assert.Equal(["b.com", "a.com"], Names(ConfigEdits.Reorder(config, [b, a])));
    }

    [Fact]
    public void ReplaceRule_KeepsItsPlace_AndDeclaresTheProfile()
    {
        Rule a = Rule(new(RulePatternKind.Site, "a.com"));
        Rule b = Rule(new(RulePatternKind.Site, "b.com"));
        AppConfig config = TestConfig.WithRules(a, b);
        ProfileSpec work = new() { Id = "chrome-work", BrowserId = "chrome", Directory = "Profile 1" };

        config = ConfigEdits.ReplaceRule(config, a, a with { Name = "changed" }, work);

        Assert.Equal(["changed", "b.com"], Names(config));
        Assert.Equal("chrome-work", config.Rules[0].Then.ProfileId);
        Assert.Single(config.Profiles);
    }

    private static Rule Rule(RulePattern pattern) => new()
    {
        Name = pattern.Text,
        When = pattern.ToWhen(),
        Then = new RuleThen { Browser = "chrome" },
    };

    private static IEnumerable<string> Names(AppConfig config) => ConfigEdits.InOrder(config.Rules).Select(r => r.Name);
}
