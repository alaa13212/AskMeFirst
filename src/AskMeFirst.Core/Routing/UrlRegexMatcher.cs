using System.Text.RegularExpressions;
using AskMeFirst.Core.Config;

namespace AskMeFirst.Core.Routing;

public sealed class UrlRegexMatcher : IPredicateMatcher
{
    private static readonly Dictionary<string, Regex?> Cache = new(StringComparer.Ordinal);

    public bool Matches(RuleWhen ruleWhen, RoutingContext ctx)
    {
        if (ruleWhen.UrlRegex is not { Length: > 0 } pattern)
        {
            return true;
        }
        if (!Cache.TryGetValue(pattern, out Regex? regex))
        {
            regex = TryCompile(pattern);
            Cache[pattern] = regex;
        }
        return regex is not null && regex.IsMatch(ctx.Url.AbsoluteUri);
    }

    /// <summary>Returns the compiled pattern, or null when it is not a valid regex.</summary>
    public static Regex? TryCompile(string pattern)
    {
        try
        {
            return new Regex(pattern, RegexOptions.Compiled | RegexOptions.CultureInvariant);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}