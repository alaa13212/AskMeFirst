namespace AskMeFirst.Core.Abstractions;

/// <summary>The usable area of a screen in physical pixels.</summary>
public sealed record ScreenBounds(int X, int Y, int Width, int Height, bool IsPrimary = true, double Scaling = 1)
{
    public bool Contains(CursorPosition point) =>
        point.X >= X && point.X < X + Width && point.Y >= Y && point.Y < Y + Height;
}
