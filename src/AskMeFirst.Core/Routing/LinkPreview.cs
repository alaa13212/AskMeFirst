using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Routing;

/// <summary>Where a link would go: the rule that catches it, the browser it opens in (null when asking) and the final link.</summary>
public sealed record LinkPreview(Rule? Rule, Browser? Browser, Uri FinalUrl)
{
    public static LinkPreview Run(
        Uri url,
        AppConfig config,
        IBrowserInventory inventory,
        IBrowserProfileDetector detector,
        ILogger logger,
        string? fromApp = null)
    {
        PredicateEvaluator evaluator = new(RoutingDefaults.Matchers());
        RoutingContext context = RoutingContext.Create(url, DateTimeOffset.UtcNow, fromApp: fromApp);
        TrackingStripper stripper = new(config);

        Rule? rule = RuleEngine.FindMatch(config.Rules, context, evaluator);
        RoutingIntent? intent = new RuleMatchingResolver(config.Rules, evaluator).Resolve(context);
        if (intent is not null)
        {
            RoutingExecutor executor = new(inventory, new ProfileResolver(detector, config.Profiles, logger), stripper, config);
            if (executor.Execute(intent, url) is Success success)
            {
                return new LinkPreview(rule, success.Browser, success.FinalUrl);
            }
        }
        return new LinkPreview(rule, null, stripper.StripIfEnabled(url));
    }
}
