namespace AskMeFirst.Platforms.MacOs;

/// <summary>Works out which app bundle a program belongs to.</summary>
public static class MacOsAppBundle
{
    private const string Extension = ".app";

    /// <summary>Returns the outermost bundle around a program, or null when it is not part of an app.</summary>
    public static string? Around(string? programPath)
    {
        if (string.IsNullOrEmpty(programPath))
        {
            return null;
        }
        int end = $"{programPath}/".IndexOf(Extension + "/", StringComparison.OrdinalIgnoreCase);
        return end < 0 ? null : programPath[..(end + Extension.Length)];
    }

    /// <summary>Returns the bundle's file name without ".app".</summary>
    public static string NameOf(string bundlePath) => TrimExtension(Path.GetFileName(bundlePath));

    public static string TrimExtension(string name) =>
        name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? name[..^Extension.Length] : name;
}
