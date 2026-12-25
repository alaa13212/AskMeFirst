using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;
using AskMeFirst.Core.Routing;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AskMeFirst.ConfigUi.ViewModels;

public sealed partial class BrowsersPageViewModel(ConfigWindowViewModel window) : ObservableObject, IReorderable
{
    public ConfigWindowViewModel Window => window;

    public ObservableCollection<BrowserRowViewModel> Rows { get; } = [];

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    public void Refresh()
    {
        DestinationCatalog catalog = window.Catalog;
        HashSet<string> detected = new(
            window.Services.DetectedBrowsers.Discover().Select(b => b.Id), StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < catalog.Choices.Count; i++)
        {
            Destination destination = catalog.Choices[i];
            PickerMenuEntry entry = catalog.Entries[i];
            BrowserRowViewModel? row = Rows.Skip(i).FirstOrDefault(r => r.Targets(destination));
            if (row is null)
            {
                row = new BrowserRowViewModel(this, destination);
                Rows.Insert(i, row);
            }
            else if (Rows.IndexOf(row) != i)
            {
                Rows.Move(Rows.IndexOf(row), i);
            }
            row.Show(destination, entry.Option.Name, !entry.Hidden, !detected.Contains(destination.BrowserId!));
        }
        while (Rows.Count > catalog.Choices.Count)
        {
            Rows.RemoveAt(Rows.Count - 1);
        }
        IsEmpty = Rows.Count == 0;
        NumberRows();
    }

    public void MoveRow(int oldIndex, int newIndex)
    {
        Rows.Move(oldIndex, newIndex);
        NumberRows();
    }

    public void SaveOrder() => Save(notice: null);

    public void Shift(BrowserRowViewModel row, int by)
    {
        int from = Rows.IndexOf(row);
        int to = from + by;
        if (from >= 0 && to >= 0 && to < Rows.Count)
        {
            MoveRow(from, to);
            SaveOrder();
        }
    }

    public void Remove(BrowserRowViewModel row)
    {
        string id = row.Destination.BrowserId!;
        window.Apply(
            c => c with
            {
                Browsers = [.. c.Browsers.Where(b => !Is(b.Id, id))],
                Picker = [.. c.Picker.Where(p => !Is(p.Browser, id))],
            },
            $"Removed {row.Destination.Title}.");
    }

    /// <summary>Adds an app that was not detected.</summary>
    public void AddApp(string path)
    {
        Browser? known = window.Catalog.Inventory.Discover().FirstOrDefault(b => Is(b.ExecutablePath, path));
        if (known is not null)
        {
            window.Notice = new NoticeViewModel($"{known.DisplayName} is already in the list.");
            return;
        }
        BrowserSpec spec = new() { Id = UniqueId(path), DisplayName = NameOf(path), Executable = path };
        window.Apply(c => c with { Browsers = [.. c.Browsers, spec] }, $"Added {spec.DisplayName}.");
    }

    [RelayCommand]
    private async Task ScanAgain()
    {
        await Task.Run(() => window.Services.DetectedBrowsers.Refresh());
        window.RebuildCatalog();
    }

    private void Save(string? notice)
    {
        List<PickerItem> items = [.. Rows.Select(r => r.ToItem())];
        window.Apply(
            c => c with
            {
                Picker =
                [
                    .. items,
                    .. c.Picker.Where(p => !items.Any(i => i.Targets(p.Browser, p.Profile))),
                ],
            },
            notice);
    }

    private void NumberRows()
    {
        int shown = Rows.Count(r => r.IsShown);
        int position = 0;
        foreach (BrowserRowViewModel row in Rows)
        {
            position += row.IsShown ? 1 : 0;
            row.Hotkey = row.IsShown && position <= 9 ? position.ToString(CultureInfo.InvariantCulture) : "";
            row.CanToggle = !row.IsShown || shown > 1;
        }
    }

    private string UniqueId(string path)
    {
        string slug = string.Concat(Path.GetFileNameWithoutExtension(path).ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-'));
        string id = slug;
        for (int suffix = 2; window.Catalog.Inventory.FindById(id) is not null; suffix++)
        {
            id = $"{slug}-{suffix}";
        }
        return id;
    }

    private static string NameOf(string path)
    {
        string fallback = Path.GetFileNameWithoutExtension(path);
        if (!OperatingSystem.IsWindows() || !File.Exists(path))
        {
            return fallback;
        }
        string? description = FileVersionInfo.GetVersionInfo(path).FileDescription;
        return string.IsNullOrWhiteSpace(description) ? fallback : description.Trim();
    }

    private static bool Is(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
