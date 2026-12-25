using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Platforms.MacOs;

/// <summary>Takes the app that sent the link, or the active app when the sender is not an app.</summary>
public sealed class MacOsSourceApps : ISourceApps
{
    /// <summary>System apps that open links on behalf of any app.</summary>
    private static readonly HashSet<string> Components = new(StringComparer.OrdinalIgnoreCase)
    {
        "CoreServicesUIAgent", "loginwindow",
    };

    public bool IsSupported => true;

    public SourceApp? FindOpener()
    {
        string? bundle = MacOsLinks.IsFromLink
            ? MacOsLinks.SourceBundle
            : FindBundle(MacOsProcess.ParentOf(Environment.ProcessId));
        return bundle is null ? null : Describe(bundle);
    }

    public IReadOnlyList<SourceApp> Running()
    {
        string? self = MacOsAppBundle.Around(MacOsProcess.PathOf(Environment.ProcessId));
        return
        [
            .. MacOsWorkspace.OpenBundles()
                .Where(b => b != self && !IsComponent(b))
                .Select(Describe)
                .DistinctBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    /// <summary>Returns the bundle of the app behind the process that sent a link.</summary>
    internal static string? FindBundle(int senderId) => Choose(
        MacOsProcess.PathsFrom(senderId),
        MacOsWorkspace.ActiveBundle,
        MacOsAppBundle.Around(MacOsProcess.PathOf(Environment.ProcessId)));

    /// <summary>Picks the app that opened the link from the sender, the processes that started it, and the active app.</summary>
    public static string? Choose(IEnumerable<string> senderPaths, Func<string?> activeBundle, string? self)
    {
        string? bundle = senderPaths.Select(MacOsAppBundle.Around).FirstOrDefault(b => b is not null);
        if (bundle is null || IsComponent(bundle))
        {
            bundle = activeBundle();
        }
        return bundle is null || bundle == self || IsComponent(bundle) ? null : bundle;
    }

    private static bool IsComponent(string bundle) => Components.Contains(MacOsAppBundle.NameOf(bundle));

    private static SourceApp Describe(string bundle)
    {
        string name = MacOsAppBundle.NameOf(bundle);
        string? title = MacOsWorkspace.DisplayNameOf(bundle);
        return new SourceApp(name, string.IsNullOrEmpty(title) ? name : MacOsAppBundle.TrimExtension(title));
    }
}
