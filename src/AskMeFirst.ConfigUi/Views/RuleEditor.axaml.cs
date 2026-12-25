using Avalonia;
using Avalonia.Controls;

namespace AskMeFirst.ConfigUi.Views;

public sealed partial class RuleEditor : UserControl
{
    public RuleEditor() => InitializeComponent();

    protected override void OnLoaded(Avalonia.Interactivity.RoutedEventArgs e)
    {
        base.OnLoaded(e);
        PatternBox.Focus();
        PatternBox.SelectAll();
    }
}
