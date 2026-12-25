using System.Runtime.InteropServices;

namespace AskMeFirst.Platforms.Windows;

/// <summary>Controls the console window Windows attaches to the process.</summary>
public static partial class WindowsConsole
{
    /// <summary>Closes the console window when no other process, such as a shell, shares it.</summary>
    public static void CloseIfUnshared()
    {
        uint[] processes = new uint[2];
        if (GetConsoleProcessList(processes, (uint)processes.Length) == 1)
        {
            _ = FreeConsole();
        }
    }

    [LibraryImport("kernel32.dll")]
    private static partial uint GetConsoleProcessList([Out] uint[] processList, uint count);

    [LibraryImport("kernel32.dll")]
    private static partial int FreeConsole();
}
