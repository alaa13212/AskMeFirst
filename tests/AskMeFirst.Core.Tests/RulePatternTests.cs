using AskMeFirst.Core.Config;
using AskMeFirst.Core.Routing;
using Xunit;

namespace AskMeFirst.Core.Tests;

public class RulePatternTests
{
    [Theory]
    [InlineData(RulePatternKind.Site, "https://www.github.com/a?b=1", true, "github.com")]
    [InlineData(RulePatternKind.Site, "docs.google.com", false, "docs.google.com")]
    [InlineData(RulePatternKind.PartOfSite, "https://github.com/team/", false, "github.com/team")]
    [InlineData(RulePatternKind.Regex, @"^https://a\.com/\d+", false, @"^https://a\.com/\d+")]
    public void Parse_RoundTripsThroughRuleConditions(RulePatternKind kind, string text, bool subdomains, string expected)
    {
        Assert.Null(RulePattern.TryParse(kind, text, subdomains, out RulePattern? pattern));

        Assert.Equal(expected, pattern!.Text);
        Assert.Equal(pattern, RulePattern.From(pattern.ToWhen()));
    }

    [Theory]
    [InlineData(RulePatternKind.Site, "")]
    [InlineData(RulePatternKind.Site, "github")]
    [InlineData(RulePatternKind.PartOfSite, "github.com")]
    [InlineData(RulePatternKind.Regex, "invalid[")]
    public void Parse_ExplainsWhatIsMissing(RulePatternKind kind, string text)
    {
        Assert.NotNull(RulePattern.TryParse(kind, text, false, out RulePattern? pattern));
        Assert.Null(pattern);
    }

    [Fact]
    public void From_ConditionsTheEditorCannotShow_AreCustom()
    {
        RuleWhen when = new() { UrlMatchesAny = ["a.com", "b.com"], SchemeIn = ["https"] };

        Assert.Equal(RulePatternKind.Custom, RulePattern.From(when).Kind);
    }

    [Theory]
    [InlineData(RulePatternKind.Site, "https://a.b.github.com/x", true)]
    [InlineData(RulePatternKind.Site, "https://notgithub.com/", false)]
    [InlineData(RulePatternKind.PartOfSite, "https://github.com/team", true)]
    [InlineData(RulePatternKind.PartOfSite, "https://github.com/team/repo/pull/1", true)]
    [InlineData(RulePatternKind.PartOfSite, "https://github.com/teammate", false)]
    public void Pattern_CatchesExpectedLinks(RulePatternKind kind, string url, bool expected)
    {
        RulePattern pattern = new(kind, kind == RulePatternKind.Site ? "github.com" : "github.com/team", kind == RulePatternKind.Site);
        RoutingContext context = RoutingContext.Create(new Uri(url), DateTimeOffset.UnixEpoch);

        Assert.Equal(expected, TestEvaluator.Default().Matches(pattern.ToWhen(), context));
    }
}
