using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Launch;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Inventory;

/// <summary>Adds the browsers declared in the config to the detected ones and applies their overrides.</summary>
public sealed class ConfiguredBrowserInventory(
    IBrowserInventory detected,
    IReadOnlyList<BrowserSpec> specs) : IBrowserInventory
{
    private const string AutoExecutable = "auto";

    public IReadOnlyList<Browser> Discover() => Merge(detected.Discover());

    public IReadOnlyList<Browser> Refresh() => Merge(detected.Refresh());

    public Browser? FindById(string id) =>
        Discover().FirstOrDefault(b => string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase));

    private List<Browser> Merge(IReadOnlyList<Browser> browsers)
    {
        List<Browser> merged = [.. browsers];
        foreach (BrowserSpec spec in specs)
        {
            bool hasPath = !string.IsNullOrWhiteSpace(spec.Executable)
                && !string.Equals(spec.Executable, AutoExecutable, StringComparison.OrdinalIgnoreCase);
            int index = merged.FindIndex(b => string.Equals(b.Id, spec.Id, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                Browser existing = merged[index];
                merged[index] = existing with
                {
                    DisplayName = string.IsNullOrWhiteSpace(spec.DisplayName) ? existing.DisplayName : spec.DisplayName,
                    ExecutablePath = hasPath ? spec.Executable : existing.ExecutablePath,
                };
            }
            else if (hasPath && spec.Id.Length > 0)
            {
                merged.Add(new Browser
                {
                    Id = spec.Id,
                    DisplayName = string.IsNullOrWhiteSpace(spec.DisplayName) ? spec.Id : spec.DisplayName,
                    ExecutablePath = spec.Executable,
                    LaunchStrategy = BrowserLaunchStrategies.ForExecutable(spec.Executable),
                });
            }
        }
        return merged;
    }
}
