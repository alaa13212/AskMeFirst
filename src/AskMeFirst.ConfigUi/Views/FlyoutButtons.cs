using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace AskMeFirst.ConfigUi.Views;

internal static class FlyoutButtons
{
    /// <summary>Closes the flyout that contains the button.</summary>
    public static void CloseFlyout(object? button)
    {
        if ((button as Control)?.FindAncestorOfType<FlyoutPresenter>()?.Parent is Popup popup)
        {
            popup.Close();
        }
    }
}
