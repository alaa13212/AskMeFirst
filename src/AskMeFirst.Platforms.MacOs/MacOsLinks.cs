using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace AskMeFirst.Platforms.MacOs;

/// <summary>Receives the links macOS sends to the app as Apple events.</summary>
public static unsafe partial class MacOsLinks
{
    private const string CoreServices = "/System/Library/Frameworks/CoreServices.framework/CoreServices";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";

    private const string SourceVariable = "ASKMEFIRST_SOURCE_BUNDLE";

    private const uint LinkEvent = 0x4755524C; // GURL
    private const uint CoreEvents = 0x61657674; // aevt
    private const uint OpenedEvent = 0x6F617070; // oapp
    private const uint AppleEventClass = 0x65707063; // eppc
    private const uint DirectObject = 0x2D2D2D2D; // ----
    private const uint SenderProcessId = 0x73706964; // spid
    private const uint Utf8Text = 0x75746638; // utf8
    private const uint Int32 = 0x6C6F6E67; // long

    private const uint ProcessIdType = 0x6B706964; // kpid
    private const short AnyReturnId = -1;
    private const int NoReply = 1;
    private const nint DefaultTimeout = -1;

    private const nint DeliverImmediately = 4;
    private const uint Utf8Encoding = 0x08000100;
    private const int InitialLinkSize = 8192;

    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(1);

    private static string? _link;
    private static bool _isWaiting;
    private static bool _isOpened;
    private static bool _isReachable;
    private static bool _isLaunched;
    private static int _forwarded;

    /// <summary>Whether this process was started to open a link macOS sent.</summary>
    internal static bool IsFromLink { get; private set; }

    /// <summary>The app bundle the link came from, or null when it is unknown.</summary>
    internal static string? SourceBundle { get; private set; }

    /// <summary>
    /// Starts listening for links when running from the app bundle. Each link that arrives later opens in its own process.
    /// </summary>
    /// <param name="canWait">Whether to wait for the link macOS may have started the app with.</param>
    /// <returns>The link macOS started the app with, or null.</returns>
    public static string? Listen(bool canWait)
    {
        if (Environment.GetEnvironmentVariable(SourceVariable) is { } source)
        {
            Environment.SetEnvironmentVariable(SourceVariable, null);
            IsFromLink = true;
            SourceBundle = source == "-" ? null : source;
        }
        if (MacOsAppBundle.Around(Environment.ProcessPath) is null)
        {
            return null;
        }

        ListenAfterLaunch();
        if (!canWait || MacOsProcess.ParentOf(Environment.ProcessId) != MacOsProcess.Launchd)
        {
            return null;
        }

        _isReachable = true;
        _isWaiting = true;
        InstallLinkHandler();
        _ = AEInstallEventHandler(CoreEvents, OpenedEvent, &OnOpened, 0, 0);
        Stopwatch elapsed = Stopwatch.StartNew();
        while (_link is null && !_isOpened && elapsed.Elapsed < StartTimeout)
        {
            ProcessNextEvent((StartTimeout - elapsed.Elapsed).TotalSeconds);
        }
        _isWaiting = false;
        _ = AERemoveEventHandler(CoreEvents, OpenedEvent, &OnOpened, 0);
        return _link;
    }

    /// <summary>
    /// Opens the links that arrived while this process was busy, until none has come for a moment.
    /// macOS drops links sent to an app that is closing.
    /// </summary>
    public static void OpenWaiting()
    {
        Stopwatch quiet = Stopwatch.StartNew();
        while (_isReachable && quiet.Elapsed < QuietPeriod)
        {
            int before = _forwarded;
            ProcessNextEvent((QuietPeriod - quiet.Elapsed).TotalSeconds);
            if (_forwarded != before)
            {
                quiet.Restart();
            }
        }
    }

    private static void ProcessNextEvent(double timeoutSeconds)
    {
        if (ReceiveNextEvent(0, 0, Math.Max(0, timeoutSeconds), 1, out nint next) != 0)
        {
            return;
        }
        _ = GetEventClass(next) == AppleEventClass
            ? AEProcessEvent(next)
            : SendEventToEventTarget(next, GetEventDispatcherTarget());
        ReleaseEvent(next);
    }

    /// <summary>Repeats the event AppKit waits for before it finishes launching and activates the first window.</summary>
    private static void SendOpenedEvent()
    {
        int self = Environment.ProcessId;
        if (AECreateDesc(ProcessIdType, &self, sizeof(int), out Descriptor target) != 0)
        {
            return;
        }
        if (AECreateAppleEvent(CoreEvents, OpenedEvent, in target, AnyReturnId, 0, out Descriptor opened) == 0)
        {
            _ = AESendMessage(in opened, 0, NoReply, DefaultTimeout);
            _ = AEDisposeDesc(ref opened);
        }
        _ = AEDisposeDesc(ref target);
    }

    private static void InstallLinkHandler() => _ = AEInstallEventHandler(LinkEvent, LinkEvent, &OnLink, 0, 0);

    /// <summary>Takes links over from AppKit, which installs its own handler before the first update.</summary>
    private static void ListenAfterLaunch()
    {
        nint name = CFStringCreateWithCString(0, "NSApplicationDidUpdateNotification", Utf8Encoding);
        CFNotificationCenterAddObserver(CFNotificationCenterGetLocalCenter(), 0, &OnUpdated, name, 0, DeliverImmediately);
        CFRelease(name);
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnUpdated(nint center, nint observer, nint name, nint sender, nint details)
    {
        if (_isLaunched)
        {
            return;
        }
        _isLaunched = true;
        if (_isReachable)
        {
            SendOpenedEvent();
        }
        _isReachable = true;
        InstallLinkHandler();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static short OnOpened(nint appleEvent, nint reply, nint context)
    {
        _isOpened = true;
        return 0;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static short OnLink(nint appleEvent, nint reply, nint context)
    {
        try
        {
            Accept(appleEvent);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[error] a link could not be opened: {ex.Message}");
        }
        return 0;
    }

    private static void Accept(nint appleEvent)
    {
        string? link = ReadLink(appleEvent);
        if (!Uri.TryCreate(link, UriKind.Absolute, out Uri? url)
            || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            return;
        }

        string? source = MacOsSourceApps.FindBundle(ReadSender(appleEvent));
        if (_isWaiting && _link is null)
        {
            IsFromLink = true;
            SourceBundle = source;
            _link = link;
            return;
        }

        ProcessStartInfo start = new(Environment.ProcessPath!, [link!]) { UseShellExecute = false };
        start.Environment[SourceVariable] = source ?? "-";
        using Process? process = Process.Start(start);
        _forwarded++;
    }

    private static string? ReadLink(nint appleEvent)
    {
        byte[] buffer = new byte[InitialLinkSize];
        while (true)
        {
            nint size;
            fixed (byte* data = buffer)
            {
                if (AEGetParamPtr(appleEvent, DirectObject, Utf8Text, out _, data, buffer.Length, out size) != 0)
                {
                    return null;
                }
            }
            if (size <= buffer.Length)
            {
                return Encoding.UTF8.GetString(buffer, 0, (int)size);
            }
            buffer = new byte[size];
        }
    }

    private static int ReadSender(nint appleEvent)
    {
        int id = 0;
        return AEGetAttributePtr(appleEvent, SenderProcessId, Int32, out _, &id, sizeof(int), out _) == 0 ? id : 0;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct Descriptor
    {
        public uint Type;
        public nint Data;
    }

    [LibraryImport(CoreServices)]
    private static partial short AECreateDesc(uint type, void* data, nint size, out Descriptor result);

    [LibraryImport(CoreServices)]
    private static partial short AEDisposeDesc(ref Descriptor descriptor);

    [LibraryImport(CoreServices)]
    private static partial short AECreateAppleEvent(
        uint eventClass, uint eventId, in Descriptor target, short returnId, int transactionId, out Descriptor result);

    [LibraryImport(CoreServices)]
    private static partial int AESendMessage(in Descriptor appleEvent, nint reply, int mode, nint timeoutTicks);

    [LibraryImport(CoreServices)]
    private static partial short AEInstallEventHandler(
        uint eventClass, uint eventId, delegate* unmanaged[Cdecl]<nint, nint, nint, short> handler, nint context, byte isSystemWide);

    [LibraryImport(CoreServices)]
    private static partial short AERemoveEventHandler(
        uint eventClass, uint eventId, delegate* unmanaged[Cdecl]<nint, nint, nint, short> handler, byte isSystemWide);

    [LibraryImport(CoreServices)]
    private static partial short AEGetParamPtr(
        nint appleEvent, uint key, uint wantedType, out uint type, void* data, nint capacity, out nint size);

    [LibraryImport(CoreServices)]
    private static partial short AEGetAttributePtr(
        nint appleEvent, uint key, uint wantedType, out uint type, void* data, nint capacity, out nint size);

    [LibraryImport(Carbon)]
    private static partial int ReceiveNextEvent(uint typeCount, nint types, double timeoutSeconds, byte remove, out nint next);

    [LibraryImport(Carbon)]
    private static partial uint GetEventClass(nint carbonEvent);

    [LibraryImport(Carbon)]
    private static partial int AEProcessEvent(nint carbonEvent);

    [LibraryImport(Carbon)]
    private static partial nint GetEventDispatcherTarget();

    [LibraryImport(Carbon)]
    private static partial int SendEventToEventTarget(nint carbonEvent, nint target);

    [LibraryImport(Carbon)]
    private static partial void ReleaseEvent(nint carbonEvent);

    [LibraryImport(CoreFoundation, StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint CFStringCreateWithCString(nint allocator, string text, uint encoding);

    [LibraryImport(CoreFoundation)]
    private static partial nint CFNotificationCenterGetLocalCenter();

    [LibraryImport(CoreFoundation)]
    private static partial void CFNotificationCenterAddObserver(
        nint center, nint observer, delegate* unmanaged[Cdecl]<nint, nint, nint, nint, nint, void> callback, nint name, nint sender, nint behavior);

    [LibraryImport(CoreFoundation)]
    private static partial void CFRelease(nint handle);
}
