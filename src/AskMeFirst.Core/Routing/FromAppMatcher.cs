using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Routing;

public sealed class FromAppMatcher : IPredicateMatcher
{
    public bool Matches(RuleWhen ruleWhen, RoutingContext ctx) =>
        string.IsNullOrWhiteSpace(ruleWhen.FromApp) || SourceApp.SameName(ruleWhen.FromApp, ctx.FromApp);
}
