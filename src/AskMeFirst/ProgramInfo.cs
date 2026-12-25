using System.Reflection;

namespace AskMeFirst;

internal static class ProgramInfo
{
    public const string ExecutableName = "askmefirst";

    /// <summary>Product version without build metadata.</summary>
    public static readonly string Version =
        (typeof(ProgramInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
        .Split('+')[0];
}
