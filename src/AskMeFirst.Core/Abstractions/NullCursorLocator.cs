namespace AskMeFirst.Core.Abstractions;

public sealed class NullCursorLocator : ICursorLocator
{
    public CursorPosition? Locate() => null;
}
