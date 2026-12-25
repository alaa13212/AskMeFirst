using AskMeFirst.Core.Config;

namespace AskMeFirst.Core.Routing;

public static class RuleEngine
{
    public static RoutingDecision? Evaluate(
        IReadOnlyList<Rule> rules,
        RoutingContext ctx,
        PredicateEvaluator evaluator) =>
        FindMatch(rules, ctx, evaluator) is { } rule ? ToDecision(rule.Then) : null;

    /// <summary>Returns the highest-priority matching rule. The earlier rule wins a tie.</summary>
    public static Rule? FindMatch(
        IReadOnlyList<Rule> rules,
        RoutingContext ctx,
        PredicateEvaluator evaluator)
    {
        Rule? best = null;
        foreach (Rule rule in rules)
        {
            if ((best is null || rule.Priority > best.Priority) && evaluator.Matches(rule.When, ctx))
            {
                best = rule;
            }
        }
        return best;
    }

    private static RoutingDecision ToDecision(RuleThen then)
    {
        return new RoutingDecision
        {
            BrowserId = then.Browser,
            ProfileId = then.ProfileId,
            Private = then.Private,
            StripTracking = then.StripTracking,
        };
    }
}