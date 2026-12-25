using System.Runtime.InteropServices;
using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Platforms.Windows;

public sealed partial class WindowsCursorLocator : ICursorLocator
{
    public CursorPosition? Locate()
    {
        return GetCursorPos(out Point point) != 0 ? new CursorPosition(point.X, point.Y) : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [LibraryImport("user32.dll")]
    private static partial int GetCursorPos(out Point point);
}
