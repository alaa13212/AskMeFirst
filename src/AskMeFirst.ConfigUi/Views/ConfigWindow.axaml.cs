using AskMeFirst.ConfigUi.ViewModels;
using Avalonia.Controls;

namespace AskMeFirst.ConfigUi.Views;

public sealed partial class ConfigWindow : Window
{
    private bool _wasActive;

    public ConfigWindow()
    {
        InitializeComponent();
        Activated += OnActivated;
    }

    private void OnActivated(object? sender, EventArgs e)
    {
        if (_wasActive)
        {
            (DataContext as ConfigWindowViewModel)?.Reload();
        }
        _wasActive = true;
    }
}
