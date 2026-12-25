namespace AskMeFirst.Core.Models;

/// <summary>An app that links are clicked in.</summary>
/// <param name="Name">The program's file name without its extension, as rules refer to it.</param>
/// <param name="DisplayName">The name shown to people.</param>
public sealed record SourceApp(string Name, string DisplayName)
{
    private const string Extension = ".exe";

    /// <summary>Whether two program names mean the same app, ignoring case and ".exe".</summary>
    public static bool SameName(string? left, string? right) =>
        left is not null && right is not null
        && string.Equals(Trim(left), Trim(right), StringComparison.OrdinalIgnoreCase);

    private static string Trim(string name)
    {
        string trimmed = name.Trim();
        return trimmed.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? trimmed[..^Extension.Length] : trimmed;
    }
}
