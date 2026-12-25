using System.Runtime.InteropServices;

namespace AskMeFirst.Platforms.Windows;

/// <summary>Finds which programs own the windows on screen.</summary>
internal static partial class WindowsAppWindows
{
    private const uint Next = 2;
    private const uint Owner = 4;

    /// <summary>Returns the program file behind the active window.</summary>
    public static string? ActivePath() => PathOf(GetForegroundWindow());

    /// <summary>Returns the program files that have a visible, titled window.</summary>
    public static IEnumerable<string> VisiblePaths()
    {
        for (nint window = GetTopWindow(0); window != 0; window = GetWindow(window, Next))
        {
            if (IsWindowVisible(window) != 0
                && GetWindow(window, Owner) == 0
                && GetWindowTextLength(window) > 0
                && PathOf(window) is { } path)
            {
                yield return path;
            }
        }
    }

    private static string? PathOf(nint window)
    {
        if (window == 0)
        {
            return null;
        }
        nint storeApp = FindWindowEx(window, 0, "Windows.UI.Core.CoreWindow", null);
        _ = GetWindowThreadProcessId(storeApp != 0 ? storeApp : window, out uint processId);
        return WindowsProcess.PathOf(processId);
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    private static partial nint GetTopWindow(nint parent);

    [LibraryImport("user32.dll")]
    private static partial nint GetWindow(nint window, uint relation);

    [LibraryImport("user32.dll")]
    private static partial int IsWindowVisible(nint window);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
    private static partial int GetWindowTextLength(nint window);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowEx(nint parent, nint after, string className, string? title);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint window, out uint processId);
}
