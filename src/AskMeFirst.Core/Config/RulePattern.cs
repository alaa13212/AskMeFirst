using AskMeFirst.Core.Routing;

namespace AskMeFirst.Core.Config;

/// <summary>User-facing form of a rule's conditions.</summary>
public sealed record RulePattern(RulePatternKind Kind, string Text, bool IncludeSubdomains = false, string? FromApp = null)
{
    private const string SubdomainPrefix = "*.";
    private const string AnySubpath = "/**";

    /// <summary>What the pattern catches, in words.</summary>
    public string Label => (Kind, FromApp) switch
    {
        (RulePatternKind.Everything, null) => "every link",
        (RulePatternKind.Everything, _) => $"Any link from {FromApp}",
        (_, null) => Text,
        _ => $"{Text} from {FromApp}",
    };

    public static RulePattern From(RuleWhen when) =>
        FromLink(when) with { FromApp = string.IsNullOrWhiteSpace(when.FromApp) ? null : when.FromApp };

    private static RulePattern FromLink(RuleWhen when)
    {
        IReadOnlyList<string> any = when.UrlMatchesAny ?? [];
        bool hasRegex = !string.IsNullOrEmpty(when.UrlRegex);
        bool hasOther = when.UrlMatchesAll is { Count: > 0 } || when.SchemeIn is { Count: > 0 };

        if (!hasOther && hasRegex && any.Count == 0)
        {
            return new RulePattern(RulePatternKind.Regex, when.UrlRegex!);
        }
        if (!hasOther && !hasRegex)
        {
            if (any.Count == 0)
            {
                return new RulePattern(RulePatternKind.Everything, "");
            }
            if (any.Count == 1 && !any[0].Contains('/'))
            {
                bool subdomains = any[0].StartsWith(SubdomainPrefix, StringComparison.Ordinal);
                string host = subdomains ? any[0][SubdomainPrefix.Length..] : any[0];
                if (!host.Contains('*'))
                {
                    return new RulePattern(RulePatternKind.Site, host, subdomains);
                }
            }
            if (any.Count == 2 && !any[0].Contains('*') && any[1] == any[0] + AnySubpath)
            {
                return new RulePattern(RulePatternKind.PartOfSite, any[0]);
            }
        }
        return new RulePattern(RulePatternKind.Custom, Describe(when));
    }

    /// <summary>Builds a pattern from typed or pasted text. Returns an error message when the text does not fit the kind.</summary>
    public static string? TryParse(RulePatternKind kind, string text, bool includeSubdomains, out RulePattern? pattern)
    {
        pattern = null;
        if (kind == RulePatternKind.Everything)
        {
            pattern = new RulePattern(kind, "");
            return null;
        }

        string trimmed = text.Trim();
        if (kind == RulePatternKind.Regex)
        {
            if (trimmed.Length == 0)
            {
                return "Enter a regex.";
            }
            if (UrlRegexMatcher.TryCompile(trimmed) is null)
            {
                return "This regex is not valid.";
            }
            pattern = new RulePattern(kind, trimmed);
            return null;
        }

        string absolute = trimmed.Contains("://", StringComparison.Ordinal) ? trimmed : "https://" + trimmed;
        if (trimmed.Contains('*')
            || !Uri.TryCreate(absolute, UriKind.Absolute, out Uri? uri)
            || uri.Host.Length == 0
            || (!uri.Host.Contains('.') && uri.Host != "localhost"))
        {
            return "Enter a site, like github.com.";
        }

        if (kind == RulePatternKind.Site)
        {
            string host = includeSubdomains ? SiteOf(uri.Host) : uri.Host;
            pattern = new RulePattern(kind, host, includeSubdomains);
            return null;
        }

        string path = uri.AbsolutePath.TrimEnd('/');
        if (path.Length == 0)
        {
            return "Add a path after the site, like github.com/your-team.";
        }
        pattern = new RulePattern(kind, uri.Host + path);
        return null;
    }

    /// <summary>Returns the host without a leading "www.".</summary>
    public static string SiteOf(string host) =>
        host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host["www.".Length..] : host;

    public RuleWhen ToWhen() => LinkConditions() with { FromApp = FromApp };

    private RuleWhen LinkConditions() => Kind switch
    {
        RulePatternKind.Site => new RuleWhen { UrlMatchesAny = [IncludeSubdomains ? SubdomainPrefix + Text : Text] },
        RulePatternKind.PartOfSite => new RuleWhen { UrlMatchesAny = [Text, Text + AnySubpath] },
        RulePatternKind.Regex => new RuleWhen { UrlRegex = Text },
        RulePatternKind.Everything => new RuleWhen(),
        _ => throw new InvalidOperationException($"A {Kind} pattern cannot be rebuilt."),
    };

    private static string Describe(RuleWhen when)
    {
        List<string> parts = [.. when.UrlMatchesAny ?? [], .. when.UrlMatchesAll ?? []];
        if (!string.IsNullOrEmpty(when.UrlRegex))
        {
            parts.Add(when.UrlRegex);
        }
        if (when.SchemeIn is { Count: > 0 } schemes)
        {
            parts.Add(string.Join(" or ", schemes) + " links");
        }
        return string.Join(", ", parts);
    }
}
