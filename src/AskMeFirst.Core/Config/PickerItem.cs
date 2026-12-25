namespace AskMeFirst.Core.Config;

/// <summary>Position, name and visibility of one browser or browser profile in the picker.</summary>
public sealed record PickerItem
{
    public required string Browser { get; init; }

    public string? Profile { get; init; }

    public string? Name { get; init; }

    public bool Hidden { get; init; }

    public bool Targets(string browserId, string? profileDirectory) =>
        string.Equals(Browser, browserId, StringComparison.OrdinalIgnoreCase)
        && string.Equals(Profile, profileDirectory, StringComparison.OrdinalIgnoreCase);
}
