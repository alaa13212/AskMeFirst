using System.Runtime.InteropServices;
using AskMeFirst.Core.Abstractions;

namespace AskMeFirst.Platforms.Windows;

public sealed partial class WindowsNotifier(ILogger logger) : INotifier
{
    private const uint WarningIcon = 0x30;
    private const uint SetForeground = 0x10000;
    private const uint TopMost = 0x40000;

    public void Show(string title, string message)
    {
        logger.LogInfo($"[notify] {title}: {message}");
        _ = MessageBoxW(0, message, title, WarningIcon | SetForeground | TopMost);
    }

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBoxW(nint owner, string text, string caption, uint type);
}
