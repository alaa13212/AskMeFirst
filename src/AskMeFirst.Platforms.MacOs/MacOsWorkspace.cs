using System.Runtime.InteropServices;

namespace AskMeFirst.Platforms.MacOs;

/// <summary>Asks AppKit which apps are open.</summary>
internal static partial class MacOsWorkspace
{
    private const string ObjectiveC = "/usr/lib/libobjc.dylib";
    private const string AppKit = "/System/Library/Frameworks/AppKit.framework/AppKit";
    private const nint RegularApp = 0;

    static MacOsWorkspace()
    {
        NativeLibrary.Load(AppKit);
    }

    /// <summary>Returns the bundle of the active app.</summary>
    public static string? ActiveBundle() => BundleOf(Send(Shared(), Selector("frontmostApplication")));

    /// <summary>Returns the bundles of the apps that appear in the Dock.</summary>
    public static IEnumerable<string> OpenBundles()
    {
        nint apps = Send(Shared(), Selector("runningApplications"));
        nint count = Send(apps, Selector("count"));
        for (nint i = 0; i < count; i++)
        {
            nint app = Send(apps, Selector("objectAtIndex:"), i);
            if (Send(app, Selector("activationPolicy")) == RegularApp && BundleOf(app) is { } bundle)
            {
                yield return bundle;
            }
        }
    }

    /// <summary>Returns the name Finder shows for a bundle.</summary>
    public static string? DisplayNameOf(string bundlePath)
    {
        nint files = Send(Class("NSFileManager"), Selector("defaultManager"));
        nint path = Send(Class("NSString"), Selector("stringWithUTF8String:"), bundlePath);
        return TextOf(Send(files, Selector("displayNameAtPath:"), path));
    }

    private static nint Shared() => Send(Class("NSWorkspace"), Selector("sharedWorkspace"));

    private static string? BundleOf(nint app) =>
        MacOsAppBundle.Around(TextOf(Send(Send(app, Selector("bundleURL")), Selector("path"))));

    private static string? TextOf(nint text) => Marshal.PtrToStringUTF8(Send(text, Selector("UTF8String")));

    [LibraryImport(ObjectiveC, EntryPoint = "objc_getClass", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint Class(string name);

    [LibraryImport(ObjectiveC, EntryPoint = "sel_registerName", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint Selector(string name);

    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static partial nint Send(nint receiver, nint selector);

    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    private static partial nint Send(nint receiver, nint selector, nint argument);

    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint Send(nint receiver, nint selector, string argument);
}
