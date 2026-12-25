using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace AskMeFirst.Platforms.Windows;

/// <summary>Looks up running processes, including elevated ones.</summary>
internal static partial class WindowsProcess
{
    private const uint QueryLimitedInformation = 0x1000;

    /// <summary>Returns the program files of the parent process, its parent, and so on.</summary>
    public static IEnumerable<string> AncestorPaths()
    {
        uint id = (uint)Environment.ProcessId;
        while (ParentOf(id) is { } parent && PathOf(parent) is { } path)
        {
            yield return path;
            id = parent;
        }
    }

    public static string? PathOf(uint processId)
    {
        using SafeProcessHandle process = OpenProcess(QueryLimitedInformation, 0, processId);
        if (process.IsInvalid)
        {
            return null;
        }
        char[] buffer = new char[1024];
        uint size = (uint)buffer.Length;
        return QueryFullProcessImageName(process, 0, buffer, ref size) != 0 ? new string(buffer, 0, (int)size) : null;
    }

    /// <summary>Returns the parent's id, or null when the parent has already closed.</summary>
    private static uint? ParentOf(uint processId)
    {
        using SafeProcessHandle process = OpenProcess(QueryLimitedInformation, 0, processId);
        if (process.IsInvalid
            || NtQueryInformationProcess(process, 0, out BasicInformation information, Marshal.SizeOf<BasicInformation>(), out _) != 0)
        {
            return null;
        }
        uint parentId = (uint)information.ParentId;
        using SafeProcessHandle parent = OpenProcess(QueryLimitedInformation, 0, parentId);
        bool isOlder = !parent.IsInvalid
            && GetProcessTimes(process, out long started, out _, out _, out _) != 0
            && GetProcessTimes(parent, out long parentStarted, out _, out _, out _) != 0
            && parentStarted <= started;
        return isOlder ? parentId : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicInformation
    {
        public nint ExitStatus;
        public nint EnvironmentBlock;
        public nint AffinityMask;
        public nint BasePriority;
        public nint ProcessId;
        public nint ParentId;
    }

    [LibraryImport("kernel32.dll")]
    private static partial SafeProcessHandle OpenProcess(uint access, int inheritHandle, uint processId);

    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int QueryFullProcessImageName(SafeProcessHandle process, uint flags, [Out] char[] path, ref uint size);

    [LibraryImport("kernel32.dll")]
    private static partial int GetProcessTimes(
        SafeProcessHandle process, out long created, out long exited, out long kernel, out long user);

    [LibraryImport("ntdll.dll")]
    private static partial int NtQueryInformationProcess(
        SafeProcessHandle process, int informationClass, out BasicInformation information, int length, out int returnedLength);
}
