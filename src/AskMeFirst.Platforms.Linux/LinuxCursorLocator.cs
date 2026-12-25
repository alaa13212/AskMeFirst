using System.Runtime.InteropServices;
using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Platforms.Linux;

/// <summary>Reads the pointer position from X11. Wayland does not share it with apps.</summary>
public sealed partial class LinuxCursorLocator : ICursorLocator
{
    private const string X11 = "libX11.so.6";

    public CursorPosition? Locate()
    {
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
        {
            return null;
        }
        try
        {
            return QueryPointer();
        }
        catch (DllNotFoundException)
        {
            return null;
        }
    }

    private static CursorPosition? QueryPointer()
    {
        nint display = XOpenDisplay(0);
        if (display == 0)
        {
            return null;
        }
        int found = XQueryPointer(
            display, XDefaultRootWindow(display), out _, out _, out int x, out int y, out _, out _, out _);
        _ = XCloseDisplay(display);
        return found != 0 ? new CursorPosition(x, y) : null;
    }

    [LibraryImport(X11)]
    private static partial nint XOpenDisplay(nint name);

    [LibraryImport(X11)]
    private static partial nint XDefaultRootWindow(nint display);

    [LibraryImport(X11)]
    private static partial int XQueryPointer(
        nint display,
        nint window,
        out nint root,
        out nint child,
        out int rootX,
        out int rootY,
        out int windowX,
        out int windowY,
        out uint mask);

    [LibraryImport(X11)]
    private static partial int XCloseDisplay(nint display);
}
