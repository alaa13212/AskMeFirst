using AskMeFirst.Core.Abstractions;
using AskMeFirst.Core.Config;
using AskMeFirst.Core.Models;

namespace AskMeFirst.Core.Routing;

/// <summary>Builds the picker request for a URL: cleaned link, pending unshorten task and visible browsers.</summary>
public sealed class PickerRequestBuilder(
    IBrowserInventory inventory,
    IBrowserProfileDetector profileDetector,
    IReadOnlyList<PickerItem> pickerItems,
    TrackingStripper stripper,
    IUnshortenTaskBuilder unshortenTasks)
{
    public PickerRequest Build(Uri url, SourceApp? fromApp = null)
    {
        IReadOnlyList<PickerBrowserOption> options = PickerOptions.Build(inventory.Discover(), profileDetector);
        return new PickerRequest(
            OriginalUrl: stripper.StripIfEnabled(url),
            UnshortenTask: unshortenTasks.Build(url),
            AvailableBrowsers: PickerMenu.Visible(options, pickerItems),
            FromApp: fromApp);
    }
}
