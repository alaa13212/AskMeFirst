using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Inventory;
using AskMeFirst.Core.Models;
using AskMeFirst.Core.Routing;
using AskMeFirst.ConfigUi.Services;
using Avalonia.Media.Imaging;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>Every installed browser and profile, named and ordered as in the picker.</summary>
public sealed class DestinationCatalog
{
    private readonly IReadOnlyList<Browser> _browsers;
    private readonly ConfigUiServices _services;
    private readonly Dictionary<string, Bitmap?> _icons;
    private ProfileResolver _resolver;

    public DestinationCatalog(AppConfig config, ConfigUiServices services)
    {
        _services = services;
        Inventory = new ConfiguredBrowserInventory(services.DetectedBrowsers, config.Browsers);
        _browsers = Inventory.Discover();
        _resolver = new ProfileResolver(services.Profiles, config.Profiles, services.Logger);

        _icons = _browsers
            .DistinctBy(b => b.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(b => b.Id, b => LoadIcon(b, services.Icons), StringComparer.OrdinalIgnoreCase);
        Entries = PickerMenu.Arrange(PickerOptions.Build(_browsers, services.Profiles), config.Picker);
        Choices = [.. Entries.Select(e => new Destination(
            e.Option.Browser.Id,
            e.Option.Browser,
            e.Option.Profile,
            e.Option.Name ?? e.Option.Profile?.Name ?? e.Option.Browser.DisplayName,
            e.Option.Name is null && e.Option.Profile is null ? null : e.Option.Browser.DisplayName,
            _icons[e.Option.Browser.Id]))];
    }

    public IBrowserInventory Inventory { get; }

    /// <summary>The picker layout, in the same order as <see cref="Choices"/>.</summary>
    public IReadOnlyList<PickerMenuEntry> Entries { get; }

    public IReadOnlyList<Destination> Choices { get; }

    /// <summary>Resolves rules with these declared profiles from now on.</summary>
    public void UseProfiles(IReadOnlyList<ProfileSpec> profiles) =>
        _resolver = new ProfileResolver(_services.Profiles, profiles, _services.Logger);

    /// <summary>Finds the place a rule opens links in.</summary>
    public Destination ForRule(RuleThen then)
    {
        Browser? browser = _browsers.FirstOrDefault(b => string.Equals(b.Id, then.Browser, StringComparison.OrdinalIgnoreCase));
        return browser is null
            ? Missing(then.Browser)
            : Find(browser.Id, _resolver.Resolve(browser, then.ProfileId).Profile?.DirectoryName);
    }

    public Destination Find(string browserId, string? profileDirectory)
    {
        Destination? choice = Choices.FirstOrDefault(c =>
            string.Equals(c.BrowserId, browserId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(c.Profile?.DirectoryName, profileDirectory, StringComparison.OrdinalIgnoreCase));
        if (choice is not null)
        {
            return choice;
        }
        Browser? browser = Inventory.FindById(browserId);
        return browser is null
            ? Missing(browserId)
            : new Destination(browser.Id, browser, null, browser.DisplayName, null, _icons[browser.Id]);
    }

    private static Destination Missing(string browserId) =>
        new(browserId, null, null, browserId.Length == 0 ? "No browser" : browserId, "not installed");

    private static Bitmap? LoadIcon(Browser browser, IIconProvider icons)
    {
        byte[]? png = icons.GetBrowserIconPng(browser.Id, browser.ExecutablePath, browser.IconName);
        if (png is null or { Length: 0 })
        {
            return null;
        }
        try
        {
            return new Bitmap(new MemoryStream(png));
        }
        catch (Exception)
        {
            return null;
        }
    }
}
