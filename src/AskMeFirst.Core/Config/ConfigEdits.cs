using System.Text.Json;

namespace AskMeFirst.Core.Config;

/// <summary>Pure edits that keep rules in a working order and profiles declared.</summary>
public static class ConfigEdits
{
    private const int DefaultPriority = 50;
    private const int AnyLink = 2000;

    /// <summary>Returns the rules in the order they are evaluated.</summary>
    public static IReadOnlyList<Rule> InOrder(IReadOnlyList<Rule> rules) =>
        [.. rules.OrderByDescending(r => r.Priority)];

    public static bool IsCatchAll(Rule rule) =>
        RulePattern.From(rule.When) is { Kind: RulePatternKind.Everything, FromApp: null };

    public static bool Same(Rule left, Rule right) => Json(left) == Json(right);

    /// <summary>Adds a rule ahead of the first broader rule, so it is never shadowed by one.</summary>
    public static AppConfig AddRule(AppConfig config, Rule rule, ProfileSpec? profile = null)
    {
        (AppConfig next, Rule targeted) = Target(config, rule, profile);
        List<Rule> rules = [.. next.Rules];
        int breadth = Breadth(targeted);
        Rule? broader = InOrder(rules).FirstOrDefault(r => Breadth(r) > breadth || SameConditions(r, targeted));
        if (broader is null)
        {
            int lowest = rules.Count == 0 ? DefaultPriority : Math.Min(DefaultPriority, rules.Min(r => r.Priority));
            rules.Add(targeted with { Priority = lowest });
        }
        else
        {
            int index = rules.FindIndex(r => ReferenceEquals(r, broader));
            rules.Insert(index, targeted with { Priority = broader.Priority });
        }
        return next with { Rules = rules };
    }

    /// <summary>Adds a remembered rule, replacing an earlier remembered rule for the same links.</summary>
    public static AppConfig Remember(AppConfig config, Rule rule, ProfileSpec? profile = null)
    {
        List<Rule> kept = config.Rules
            .Where(r => r.Origin != RuleOrigin.Remember || !SameConditions(r, rule))
            .ToList();
        return AddRule(config with { Rules = kept }, rule, profile);
    }

    public static AppConfig ReplaceRule(AppConfig config, Rule original, Rule replacement, ProfileSpec? profile = null)
    {
        (AppConfig next, Rule targeted) = Target(config, replacement, profile);
        List<Rule> rules = [.. next.Rules];
        int index = rules.FindIndex(r => Same(r, original));
        if (index < 0)
        {
            return AddRule(config, replacement, profile);
        }
        rules[index] = targeted with { Priority = rules[index].Priority };
        return next with { Rules = rules };
    }

    public static AppConfig RemoveRule(AppConfig config, Rule rule)
    {
        List<Rule> rules = [.. config.Rules];
        int index = rules.FindIndex(r => Same(r, rule));
        if (index >= 0)
        {
            rules.RemoveAt(index);
        }
        return config with { Rules = rules };
    }

    /// <summary>Stores the rules in the given order. Rules missing from the list keep their place after it.</summary>
    public static AppConfig Reorder(AppConfig config, IReadOnlyList<Rule> ordered)
    {
        List<Rule> remaining = [.. InOrder(config.Rules)];
        List<Rule> result = [];
        foreach (Rule rule in ordered)
        {
            int index = remaining.FindIndex(r => Same(r, rule));
            if (index >= 0)
            {
                result.Add(remaining[index]);
                remaining.RemoveAt(index);
            }
        }
        result.AddRange(remaining);
        IEnumerable<Rule> catchAllLast = result.Where(r => !IsCatchAll(r)).Concat(result.Where(IsCatchAll));
        return config with { Rules = [.. catchAllLast.Select(r => r with { Priority = 0 })] };
    }

    /// <summary>Sets where links without a matching rule open, or asks for them when <paramref name="browserId"/> is null.</summary>
    public static AppConfig SetCatchAll(AppConfig config, string? browserId, ProfileSpec? profile = null)
    {
        AppConfig cleared = config with { Rules = [.. config.Rules.Where(r => !IsCatchAll(r))] };
        if (browserId is null)
        {
            return cleared;
        }
        Rule rule = new() { Name = "Everything else", Then = new RuleThen { Browser = browserId } };
        return AddRule(cleared, rule, profile);
    }

    private static (AppConfig Config, Rule Rule) Target(AppConfig config, Rule rule, ProfileSpec? profile)
    {
        if (profile is null)
        {
            return (config, rule);
        }
        ProfileSpec? declared = config.Profiles.FirstOrDefault(p =>
            string.Equals(p.BrowserId, profile.BrowserId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(p.Directory, profile.Directory, StringComparison.OrdinalIgnoreCase));
        if (declared is null)
        {
            declared = profile with { Id = UniqueId(config.Profiles, profile.Id) };
            config = config with { Profiles = [.. config.Profiles, declared] };
        }
        return (config, rule with { Then = rule.Then with { ProfileId = declared.Id } });
    }

    private static string UniqueId(IReadOnlyList<ProfileSpec> profiles, string baseId)
    {
        string id = baseId;
        for (int suffix = 2; profiles.Any(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)); suffix++)
        {
            id = $"{baseId}-{suffix}";
        }
        return id;
    }

    /// <summary>Ranks how many links a rule catches. Rules for one app rank below all others.</summary>
    private static int Breadth(Rule rule)
    {
        RulePattern pattern = RulePattern.From(rule.When);
        int links = pattern.Kind switch
        {
            RulePatternKind.Everything => AnyLink,
            RulePatternKind.Site when pattern.IncludeSubdomains => 1000 - pattern.Text.Count(c => c == '.'),
            RulePatternKind.Site => 1,
            _ => 0,
        };
        return pattern.FromApp is null ? links : links - (2 * AnyLink);
    }

    private static bool SameConditions(Rule left, Rule right) =>
        Json(new Rule { When = left.When }) == Json(new Rule { When = right.When });

    private static string Json(Rule rule) => JsonSerializer.Serialize(rule, ConfigJsonContext.Default.Rule);
}
