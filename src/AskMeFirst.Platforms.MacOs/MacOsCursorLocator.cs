using System.Runtime.InteropServices;
using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Platforms.MacOs;

public sealed partial class MacOsCursorLocator : ICursorLocator
{
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    public CursorPosition? Locate()
    {
        nint currentEvent = CGEventCreate(0);
        if (currentEvent == 0)
        {
            return null;
        }
        Point point = CGEventGetLocation(currentEvent);
        CFRelease(currentEvent);
        return new CursorPosition((int)point.X, (int)point.Y);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public double X;
        public double Y;
    }

    [LibraryImport(CoreGraphics)]
    private static partial nint CGEventCreate(nint source);

    [LibraryImport(CoreGraphics)]
    private static partial Point CGEventGetLocation(nint currentEvent);

    [LibraryImport(CoreFoundation)]
    private static partial void CFRelease(nint handle);
}
