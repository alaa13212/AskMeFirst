namespace AskMeFirst.Core.Abstractions;

public interface ICursorLocator
{
    /// <summary>Returns where the mouse pointer is, or null when the system does not say.</summary>
    CursorPosition? Locate();
}
