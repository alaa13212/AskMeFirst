using AskMeFirst.Core.Config;

namespace AskMeFirst.Core.Routing;

/// <summary>Orders, names and filters the picker options according to the config.</summary>
public static class PickerMenu
{
    /// <summary>Returns every option in menu order, hidden ones included.</summary>
    public static IReadOnlyList<PickerMenuEntry> Arrange(
        IReadOnlyList<PickerBrowserOption> options,
        IReadOnlyList<PickerItem> items)
    {
        List<PickerBrowserOption> remaining = [.. options];
        List<PickerMenuEntry> arranged = [];
        foreach (PickerItem item in items)
        {
            int index = remaining.FindIndex(o => item.Targets(o.Browser.Id, o.Profile?.DirectoryName));
            if (index < 0)
            {
                continue;
            }
            arranged.Add(new PickerMenuEntry(remaining[index] with { Name = item.Name }, item.Hidden));
            remaining.RemoveAt(index);
        }
        arranged.AddRange(remaining.Select(o => new PickerMenuEntry(o, Hidden: false)));
        return arranged;
    }

    /// <summary>Returns the options to show, or all of them when every option is hidden.</summary>
    public static IReadOnlyList<PickerBrowserOption> Visible(
        IReadOnlyList<PickerBrowserOption> options,
        IReadOnlyList<PickerItem> items)
    {
        IReadOnlyList<PickerMenuEntry> arranged = Arrange(options, items);
        List<PickerBrowserOption> visible = arranged.Where(e => !e.Hidden).Select(e => e.Option).ToList();
        return visible.Count > 0 ? visible : arranged.Select(e => e.Option).ToList();
    }
}
