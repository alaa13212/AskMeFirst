using System.Runtime.InteropServices;

namespace AskMeFirst.Platforms.MacOs;

/// <summary>Looks up running processes, including those of other users.</summary>
internal static partial class MacOsProcess
{
    public const int Launchd = 1;

    private const string LibProc = "/usr/lib/libproc.dylib";
    private const int ShortInfo = 13;
    private const int ShortInfoSize = 64;
    private const int ParentIdOffset = 4;
    private const int MaxPathLength = 4096;

    /// <summary>Returns the program files of a process, its parent, and so on, up to launchd.</summary>
    public static IEnumerable<string> PathsFrom(int processId)
    {
        for (int id = processId; id > Launchd; id = ParentOf(id))
        {
            if (PathOf(id) is { } path)
            {
                yield return path;
            }
        }
    }

    public static string? PathOf(int processId)
    {
        byte[] buffer = new byte[MaxPathLength];
        int length = proc_pidpath(processId, buffer, (uint)buffer.Length);
        return length > 0 ? System.Text.Encoding.UTF8.GetString(buffer, 0, length) : null;
    }

    /// <summary>Returns the parent's id, or 0 when the process has closed.</summary>
    public static int ParentOf(int processId)
    {
        byte[] info = new byte[ShortInfoSize];
        return proc_pidinfo(processId, ShortInfo, 0, info, info.Length) == info.Length
            ? BitConverter.ToInt32(info, ParentIdOffset)
            : 0;
    }

    [LibraryImport(LibProc)]
    private static partial int proc_pidpath(int processId, [Out] byte[] path, uint size);

    [LibraryImport(LibProc)]
    private static partial int proc_pidinfo(int processId, int kind, ulong argument, [Out] byte[] info, int size);
}
