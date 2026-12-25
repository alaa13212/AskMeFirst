using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>A short list of the user's own entries, shown as removable chips.</summary>
public sealed partial class ExtraItemsViewModel(
    string label,
    string placeholder,
    Func<string, string?> normalize,
    Action<IReadOnlyList<string>> save) : ObservableObject
{
    public string Label => label;

    public string Placeholder => placeholder;

    [ObservableProperty]
    public partial IReadOnlyList<string> Items { get; set; } = [];

    [ObservableProperty]
    public partial bool IsAdding { get; set; }

    [ObservableProperty]
    public partial string NewItem { get; set; } = "";

    [RelayCommand]
    private void StartAdding()
    {
        NewItem = "";
        IsAdding = true;
    }

    [RelayCommand]
    private void ConfirmAdding()
    {
        if (!IsAdding)
        {
            return;
        }
        IsAdding = false;
        string? item = normalize(NewItem.Trim());
        if (item is not null && !Items.Contains(item, StringComparer.OrdinalIgnoreCase))
        {
            save([.. Items, item]);
        }
    }

    [RelayCommand]
    private void CancelAdding() => IsAdding = false;

    [RelayCommand]
    private void Remove(string item) => save([.. Items.Where(i => i != item)]);
}
