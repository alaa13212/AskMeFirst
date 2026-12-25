using System.Diagnostics;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Models;
using AskMeFirst.Core.Paths;

namespace AskMeFirst.Platforms.Windows;

/// <summary>Takes the app that started this process, or the active window's app when a Windows component started it.</summary>
public sealed class WindowsSourceApps : ISourceApps
{
    /// <summary>Programs that open links on behalf of the program that started them.</summary>
    private static readonly HashSet<string> Helpers = new(StringComparer.OrdinalIgnoreCase)
    {
        "msedgewebview2", "rundll32",
    };

    /// <summary>Windows components that open links on behalf of any app.</summary>
    private static readonly HashSet<string> Components = new(StringComparer.OrdinalIgnoreCase)
    {
        "ApplicationFrameHost", "backgroundTaskHost", "conhost", "dllhost", "LaunchWinApp", "OpenWith", "RuntimeBroker",
        "sihost", "svchost", "TextInputHost",
    };

    private const string Explorer = "explorer";

    public bool IsSupported => true;

    public SourceApp? FindOpener() =>
        Choose(WindowsProcess.AncestorPaths(), WindowsAppWindows.ActivePath()) is { } path ? Describe(path) : null;

    public IReadOnlyList<SourceApp> Running() =>
    [
        .. WindowsAppWindows.VisiblePaths()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(p => !SelfExecutable.IsSelf(p) && !Components.Contains(NameOf(p)))
            .Select(Describe)
            .DistinctBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase),
    ];

    /// <summary>Picks the program that opened the link from the processes that led here and the active window.</summary>
    public static string? Choose(IEnumerable<string> ancestorPaths, string? activePath)
    {
        string? starter = ancestorPaths.FirstOrDefault(p => !Helpers.Contains(NameOf(p)));
        if (starter is not null && !Components.Contains(NameOf(starter)) && !IsExplorer(starter))
        {
            return SelfExecutable.IsSelf(starter) ? null : starter;
        }
        return activePath is null || Components.Contains(NameOf(activePath)) || SelfExecutable.IsSelf(activePath)
            ? null
            : activePath;
    }

    private static bool IsExplorer(string path) => NameOf(path).Equals(Explorer, StringComparison.OrdinalIgnoreCase);

    private static SourceApp Describe(string path)
    {
        string name = NameOf(path);
        string? description = null;
        try
        {
            description = FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return new SourceApp(name, string.IsNullOrEmpty(description) ? name : description);
    }

    private static string NameOf(string path) => Path.GetFileNameWithoutExtension(path);
}
