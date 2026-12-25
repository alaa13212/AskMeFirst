using AskMeFirst.Core.Config;
using AskMeFirst.Core.Routing;

namespace AskMeFirst.ConfigUi.ViewModels;

/// <summary>A piece of a link that is either kept or removed before opening it.</summary>
public sealed record LinkSegment(string Text, bool IsRemoved)
{
    /// <summary>Splits a link into kept and removed pieces.</summary>
    public static IReadOnlyList<LinkSegment> Split(Uri url, Uri finalUrl, AppConfig config)
    {
        string address = Display(url);
        if (url.Query.Length < 2 || url == finalUrl)
        {
            return [new LinkSegment(address, IsRemoved: false)];
        }

        IReadOnlySet<string> trackers = TrackingStripper.BuildTrackerSet(config);
        int query = address.IndexOf('?');
        List<LinkSegment> segments = [new LinkSegment(address[..query], IsRemoved: false)];
        char separator = '?';
        foreach (string pair in url.Query[1..].Split('&'))
        {
            segments.Add(new LinkSegment(separator + pair, trackers.Contains(pair.Split('=')[0])));
            separator = '&';
        }
        if (url.Fragment.Length > 0)
        {
            segments.Add(new LinkSegment(url.Fragment, IsRemoved: false));
        }
        return segments;
    }

    /// <summary>Returns the link without its scheme and trailing slash.</summary>
    public static string Display(Uri url)
    {
        string text = url.AbsoluteUri[(url.Scheme.Length + "://".Length)..];
        return url.PathAndQuery == "/" && url.Fragment.Length == 0 ? text.TrimEnd('/') : text;
    }
}
