using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AskMeFirst.ConfigUi.Views;

public sealed partial class SettingsPage : UserControl
{
    public SettingsPage() => InitializeComponent();

    private void OnConfirmed(object? sender, RoutedEventArgs e) => FlyoutButtons.CloseFlyout(sender);
}
