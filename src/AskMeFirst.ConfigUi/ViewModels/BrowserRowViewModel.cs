using AskMeFirst.Core.Config;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class BrowserRowViewModel : ReorderableRow
{
    private readonly BrowsersPageViewModel _page;
    private string? _customName;
    private bool _isShown;

    public BrowserRowViewModel(BrowsersPageViewModel page, Destination destination)
    {
        _page = page;
        Destination = destination;
    }

    [ObservableProperty]
    public partial Destination Destination { get; private set; }

    /// <summary>Whether the user added this app.</summary>
    [ObservableProperty]
    public partial bool IsAdded { get; private set; }

    /// <summary>The key that picks this row, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHotkey))]
    public partial string Hotkey { get; set; } = "";

    public bool HasHotkey => Hotkey.Length > 0;

    /// <summary>False for the last shown row, which has to stay.</summary>
    [ObservableProperty]
    public partial bool CanToggle { get; set; } = true;

    [ObservableProperty]
    public partial bool IsRenaming { get; set; }

    [ObservableProperty]
    public partial string NewName { get; set; } = "";

    public bool IsShown
    {
        get => _isShown;
        set
        {
            if (SetProperty(ref _isShown, value))
            {
                _page.SaveOrder();
            }
        }
    }

    public bool Targets(Destination other) =>
        Destination.BrowserId == other.BrowserId && Destination.Profile?.DirectoryName == other.Profile?.DirectoryName;

    public void Show(Destination destination, string? customName, bool isShown, bool isAdded)
    {
        Destination = destination;
        _customName = customName;
        IsAdded = isAdded;
        SetProperty(ref _isShown, isShown, nameof(IsShown));
    }

    public PickerItem ToItem() => new()
    {
        Browser = Destination.BrowserId!,
        Profile = Destination.Profile?.DirectoryName,
        Name = _customName,
        Hidden = !IsShown,
    };

    [RelayCommand]
    private void Rename()
    {
        NewName = Destination.Title;
        IsRenaming = true;
    }

    [RelayCommand]
    private void ConfirmRename()
    {
        if (!IsRenaming)
        {
            return;
        }
        IsRenaming = false;
        string name = NewName.Trim();
        string original = Destination.Profile?.Name ?? Destination.Browser!.DisplayName;
        string? customName = name.Length == 0 || name == original ? null : name;
        if (customName != _customName)
        {
            _customName = customName;
            _page.SaveOrder();
        }
    }

    [RelayCommand]
    private void CancelRename() => IsRenaming = false;

    [RelayCommand]
    private void MoveUp() => _page.Shift(this, -1);

    [RelayCommand]
    private void MoveDown() => _page.Shift(this, 1);

    [RelayCommand]
    private void Remove() => _page.Remove(this);
}
