using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Picker.Tests;

public sealed class FixedCursorLocator(CursorPosition position) : ICursorLocator
{
    public CursorPosition? Locate() => position;
}
