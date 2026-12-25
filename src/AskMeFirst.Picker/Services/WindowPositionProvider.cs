using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Picker.Services;

/// <summary>Places the picker under the mouse pointer, or centered on the main screen when there is no pointer position.</summary>
public sealed class WindowPositionProvider(IScreenProvider screens, ICursorLocator cursor) : IWindowPositionProvider
{
    private const int TitleBarHeight = 32;

    /// <summary>The spot in the window that lands under the pointer: the heading above the first browser.</summary>
    private static readonly CursorPosition Anchor = new(100, 104);

    public WindowPosition Compute(WindowSize windowSize)
    {
        ScreenInfo info = screens.GetScreens();
        CursorPosition? pointer = cursor.Locate();
        if (pointer is null)
        {
            return CenterOver(info.Primary, windowSize);
        }

        ScreenBounds screen = info.All.FirstOrDefault(s => s.Contains(pointer)) ?? Nearest(info, pointer);
        int width = Scale(windowSize.Width, screen);
        int height = Scale(windowSize.Height + TitleBarHeight, screen);
        return new WindowPosition(
            Fit(pointer.X - Scale(Anchor.X, screen), screen.X, screen.Width, width),
            Fit(pointer.Y - Scale(Anchor.Y, screen), screen.Y, screen.Height, height));
    }

    private static WindowPosition CenterOver(ScreenBounds area, WindowSize windowSize)
    {
        int x = area.X + (area.Width - Scale(windowSize.Width, area)) / 2;
        int y = area.Y + (area.Height - Scale(windowSize.Height, area)) / 2;
        return new WindowPosition(x, y);
    }

    private static ScreenBounds Nearest(ScreenInfo info, CursorPosition pointer)
    {
        return info.All.MinBy(s => DistanceSquared(s, pointer)) ?? info.Primary;
    }

    private static long DistanceSquared(ScreenBounds screen, CursorPosition pointer)
    {
        long dx = pointer.X - Math.Clamp(pointer.X, screen.X, screen.X + screen.Width);
        long dy = pointer.Y - Math.Clamp(pointer.Y, screen.Y, screen.Y + screen.Height);
        return (dx * dx) + (dy * dy);
    }

    private static int Scale(int length, ScreenBounds screen) => (int)Math.Round(length * screen.Scaling);

    private static int Fit(int start, int areaStart, int areaLength, int length)
    {
        return Math.Max(areaStart, Math.Min(start, areaStart + areaLength - length));
    }
}
