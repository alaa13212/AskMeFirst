using System.ComponentModel;
using System.Diagnostics;

namespace AskMeFirst.ConfigUi.Services;

public sealed class SystemOpener : ISystemOpener
{
    public bool OpenLink(Uri url)
    {
        if (Environment.ProcessPath is not string self)
        {
            return false;
        }
        return TryStart(new ProcessStartInfo(self) { ArgumentList = { url.AbsoluteUri }, UseShellExecute = false });
    }

    public bool OpenFile(string path) => TryStart(new ProcessStartInfo(path) { UseShellExecute = true });

    private static bool TryStart(ProcessStartInfo info)
    {
        try
        {
            using Process? process = Process.Start(info);
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return false;
        }
    }
}
