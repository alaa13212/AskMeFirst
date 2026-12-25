using AskMeFirst.ConfigUi.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace AskMeFirst.ConfigUi.Views;

public sealed partial class BrowsersPage : UserControl
{
    public BrowsersPage() => InitializeComponent();

    private async void OnAddApp(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } window || DataContext is not BrowsersPageViewModel page)
        {
            return;
        }
        FilePickerOpenOptions options = new() { Title = "Choose an app" };
        if (OperatingSystem.IsWindows())
        {
            options.FileTypeFilter = [new FilePickerFileType("Apps") { Patterns = ["*.exe"] }];
        }
        IReadOnlyList<IStorageFile> files = await window.StorageProvider.OpenFilePickerAsync(options);
        if (files.Count > 0 && files[0].TryGetLocalPath() is string path)
        {
            page.AddApp(path);
        }
    }

    private void OnNameBoxAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is TextBox box)
        {
            box.PropertyChanged += OnNameBoxPropertyChanged;
        }
    }

    private static void OnNameBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && sender is TextBox { IsVisible: true } box)
        {
            box.Focus();
            box.SelectAll();
        }
    }

    private void OnNameBoxLostFocus(object? sender, RoutedEventArgs e) =>
        ((sender as Control)?.DataContext as BrowserRowViewModel)?.ConfirmRenameCommand.Execute(null);
}
