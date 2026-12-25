using System.Runtime.Versioning;
using AskMeFirst.Core.Abstractions;
using AskMeFirst.Platforms.Windows;
using Microsoft.Win32;
using Xunit;

namespace AskMeFirst.Core.Tests;

[SupportedOSPlatform("windows")]
public class WindowsDefaultBrowserRegistrarTests
{
    [Fact]
    public async Task Register_ThenUnregister_WritesAndRemovesEveryKey()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        string sandbox = $@"Software\AskMeFirstTests\{Guid.NewGuid():N}";
        using RegistryKey root = Registry.CurrentUser.CreateSubKey(sandbox);
        try
        {
            WindowsDefaultBrowserRegistrar registrar = new(root, @"C:\Apps\askmefirst.exe");

            RegistrationResult registered = await registrar.RegisterAsync();

            Assert.True(registered.Success, registered.Message);
            string capabilities = Assert.IsType<string>(Read(root, @"Software\RegisteredApplications", "AskMeFirst"));
            string progId = Assert.IsType<string>(Read(root, $@"{capabilities}\URLAssociations", "https"));
            Assert.Equal(progId, Read(root, $@"{capabilities}\URLAssociations", "http"));
            Assert.Equal("", Read(root, $@"Software\Classes\{progId}", "URL Protocol"));
            Assert.Equal(
                "\"C:\\Apps\\askmefirst.exe\" \"%1\"",
                Read(root, $@"Software\Classes\{progId}\shell\open\command", ""));

            RegistrationResult removed = await registrar.UnregisterAsync();

            Assert.True(removed.Success, removed.Message);
            Assert.Null(Read(root, @"Software\RegisteredApplications", "AskMeFirst"));
            Assert.Null(root.OpenSubKey(capabilities));
            Assert.Null(root.OpenSubKey($@"Software\Classes\{progId}"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(sandbox, throwOnMissingSubKey: false);
        }
    }

    private static object? Read(RegistryKey root, string path, string name)
    {
        using RegistryKey? key = root.OpenSubKey(path);
        return key?.GetValue(name);
    }
}
