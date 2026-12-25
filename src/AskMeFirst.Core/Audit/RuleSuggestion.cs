using AskMeFirst.Core.Config;
using AskMeFirst.Core.Routing;

namespace AskMeFirst.Core.Audit;

/// <summary>A site that was always opened in the same place but has no rule yet.</summary>
public sealed record RuleSuggestion(string Site, string BrowserId, string? ProfileDirectory, int Count)
{
    private const int MinimumPicks = 3;

    public static RuleSuggestion? Find(IReadOnlyList<RecentPickEntry> picks, AppConfig config)
    {
        PredicateEvaluator evaluator = new(RoutingDefaults.Matchers());
        return picks
            .GroupBy(p => RulePattern.SiteOf(p.Url.Host), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() >= MinimumPicks)
            .Where(g => g.Select(p => (p.BrowserId, p.ProfileId)).Distinct().Count() == 1)
            .Where(g => !config.DismissedSuggestions.Contains(g.Key, StringComparer.OrdinalIgnoreCase))
            .Where(g => !g.Any(p => HasRule(p.Url, config, evaluator)))
            .OrderByDescending(g => g.Count())
            .Select(g => new RuleSuggestion(g.Key, g.First().BrowserId, g.First().ProfileId, g.Count()))
            .FirstOrDefault();
    }

    private static bool HasRule(Uri url, AppConfig config, PredicateEvaluator evaluator) =>
        RuleEngine.FindMatch(config.Rules, RoutingContext.Create(url, DateTimeOffset.UtcNow), evaluator) is not null;
}
