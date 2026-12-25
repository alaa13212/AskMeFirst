using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Config;

public sealed record ProfileSpec
{
    public required string Id { get; init; }

    public required string BrowserId { get; init; }

    public string? Name { get; init; }

    public string? Directory { get; init; }

    public string? DisplayName { get; init; }

    /// <summary>Describes a detected profile, or returns null when there is none.</summary>
    public static ProfileSpec? For(string browserId, BrowserProfile? profile)
    {
        if (profile is null)
        {
            return null;
        }
        string slug = string.Concat(profile.Name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-'));
        return new ProfileSpec
        {
            Id = $"{browserId}-{slug}",
            BrowserId = browserId,
            Name = profile.Name,
            Directory = profile.DirectoryName,
        };
    }
}
