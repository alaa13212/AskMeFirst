using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Core.Config;

public sealed class JsonConfigWriter(string configPath, ILogger logger) : IConfigWriter
{
    private readonly object _gate = new();

    public void AppendRule(Rule rule, ProfileSpec? profile = null)
    {
        lock (_gate)
        {
            AppConfig config = ConfigLoader.LoadOrDefault(configPath);
            IReadOnlyList<ProfileSpec> profiles = config.Profiles;
            if (profile is not null)
            {
                ProfileSpec declared = FindDeclared(profiles, profile) ?? profile with { Id = UniqueId(profiles, profile.Id) };
                if (!profiles.Contains(declared))
                {
                    profiles = [.. profiles, declared];
                }
                rule = rule with { Then = rule.Then with { ProfileId = declared.Id } };
            }

            IEnumerable<Rule> kept = config.Rules.Where(existing => !IsReplacedBy(existing, rule));
            AppConfig next = config with { Profiles = profiles, Rules = [.. kept, rule] };

            ConfigLoader.WriteAtomic(next, configPath);
            logger.LogInfo($"Appended rule '{rule.Name}' (priority {rule.Priority}, origin {rule.Origin}).");
        }
    }

    private static ProfileSpec? FindDeclared(IReadOnlyList<ProfileSpec> profiles, ProfileSpec wanted) =>
        profiles.FirstOrDefault(p =>
            string.Equals(p.BrowserId, wanted.BrowserId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(p.Directory, wanted.Directory, StringComparison.OrdinalIgnoreCase));

    private static string UniqueId(IReadOnlyList<ProfileSpec> profiles, string baseId)
    {
        string id = baseId;
        for (int suffix = 2; profiles.Any(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)); suffix++)
        {
            id = $"{baseId}-{suffix}";
        }
        return id;
    }

    private static bool IsReplacedBy(Rule existing, Rule added) =>
        existing.Origin == "remember"
        && added.Origin == "remember"
        && (existing.When.UrlMatchesAny ?? []).SequenceEqual(added.When.UrlMatchesAny ?? [], StringComparer.OrdinalIgnoreCase);
}
