using AskMeFirst.ConfigUi.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AskMeFirst.ConfigUi.Views;

public sealed partial class ExtraItems : UserControl
{
    public ExtraItems()
    {
        InitializeComponent();
        NewItemBox.PropertyChanged += OnNewItemBoxPropertyChanged;
    }

    private static void OnNewItemBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && sender is TextBox { IsVisible: true } box)
        {
            box.Focus();
        }
    }

    private void OnLostFocus(object? sender, RoutedEventArgs e) =>
        (DataContext as ExtraItemsViewModel)?.ConfirmAddingCommand.Execute(null);
}
