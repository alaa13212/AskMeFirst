using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using AskMeFirst.Core.Abstractions;
using Microsoft.Win32;

namespace AskMeFirst.Platforms.Windows;

[SupportedOSPlatform("windows")]
public sealed partial class WindowsDefaultBrowserRegistrar(RegistryKey root, string? executablePath = null) : IDefaultBrowserRegistrar
{
    private const string AppName = "AskMeFirst";
    private const string UrlProgId = "AskMeFirstURL";
    private const string ClientKey = @"Software\Clients\StartMenuInternet\" + AppName;
    private const string ProgIdKey = @"Software\Classes\" + UrlProgId;
    private const string RegisteredAppsKey = @"Software\RegisteredApplications";
    private const string UserChoiceKey =
        @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice";
    private const int AssociationsChanged = 0x08000000;

    public WindowsDefaultBrowserRegistrar() : this(Registry.CurrentUser)
    {
    }

    public Task<RegistrationResult> RegisterAsync(CancellationToken ct = default)
    {
        try
        {
            string exePath = executablePath
                ?? Environment.ProcessPath
                ?? throw new InvalidOperationException("Cannot determine running executable path.");
            string icon = $"{exePath},0";

            WriteProgId(exePath, icon);
            WriteClient(exePath, icon);

            using RegistryKey apps = root.CreateSubKey(RegisteredAppsKey);
            apps.SetValue(AppName, $@"{ClientKey}\Capabilities");

            NotifyShell();
            return Task.FromResult(new RegistrationResult(
                Success: true,
                Message: "Registered. To finish, open Settings > Apps > Default apps > AskMeFirst and choose Set default."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new RegistrationResult(
                Success: false,
                Message: $"Registration failed: {ex.Message}"));
        }
    }

    public Task<RegistrationResult> UnregisterAsync(CancellationToken ct = default)
    {
        try
        {
            root.DeleteSubKeyTree(ClientKey, throwOnMissingSubKey: false);
            root.DeleteSubKeyTree(ProgIdKey, throwOnMissingSubKey: false);

            using RegistryKey? apps = root.OpenSubKey(RegisteredAppsKey, writable: true);
            apps?.DeleteValue(AppName, throwOnMissingValue: false);

            NotifyShell();
            return Task.FromResult(new RegistrationResult(
                Success: true,
                Message: "Unregistered."));
        }
        catch (Exception ex)
        {
            return Task.FromResult(new RegistrationResult(
                Success: false,
                Message: $"Unregister failed: {ex.Message}"));
        }
    }

    public DefaultBrowserStatus GetStatus()
    {
        using RegistryKey? choice = root.OpenSubKey(UserChoiceKey);
        if (choice?.GetValue("ProgId") is not string progId)
        {
            return new DefaultBrowserStatus(IsDefault: null);
        }
        return progId == UrlProgId
            ? new DefaultBrowserStatus(IsDefault: true)
            : new DefaultBrowserStatus(IsDefault: false, AppNameOf(progId));
    }

    private static string? AppNameOf(string progId)
    {
        using RegistryKey? application = Registry.ClassesRoot.OpenSubKey($@"{progId}\Application");
        if (application?.GetValue("ApplicationName") is string name && !name.StartsWith('@'))
        {
            return name;
        }

        using RegistryKey? command = Registry.ClassesRoot.OpenSubKey($@"{progId}\shell\open\command");
        return ProductNameOf(command?.GetValue("") as string);
    }

    private static string? ProductNameOf(string? command)
    {
        string path = command?.Split('"', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        string? product = File.Exists(path) ? FileVersionInfo.GetVersionInfo(path).ProductName : null;
        return string.IsNullOrWhiteSpace(product) ? null : product;
    }

    private void WriteProgId(string exePath, string icon)
    {
        using RegistryKey progId = root.CreateSubKey(ProgIdKey);
        progId.SetValue("", "AskMeFirst URL");
        progId.SetValue("URL Protocol", "");

        using RegistryKey iconKey = progId.CreateSubKey("DefaultIcon");
        iconKey.SetValue("", icon);

        using RegistryKey command = progId.CreateSubKey(@"shell\open\command");
        command.SetValue("", $"\"{exePath}\" \"%1\"");
    }

    private void WriteClient(string exePath, string icon)
    {
        using RegistryKey client = root.CreateSubKey(ClientKey);
        client.SetValue("", AppName);

        using RegistryKey iconKey = client.CreateSubKey("DefaultIcon");
        iconKey.SetValue("", icon);

        using RegistryKey command = client.CreateSubKey(@"shell\open\command");
        command.SetValue("", $"\"{exePath}\"");

        using RegistryKey capabilities = client.CreateSubKey("Capabilities");
        capabilities.SetValue("ApplicationName", AppName);
        capabilities.SetValue("ApplicationDescription", "Opens each link in the right browser.");
        capabilities.SetValue("ApplicationIcon", icon);

        using RegistryKey startMenu = capabilities.CreateSubKey("StartMenu");
        startMenu.SetValue("StartMenuInternet", AppName);

        using RegistryKey urls = capabilities.CreateSubKey("URLAssociations");
        urls.SetValue("http", UrlProgId);
        urls.SetValue("https", UrlProgId);
    }

    private static void NotifyShell() => SHChangeNotify(AssociationsChanged, 0, 0, 0);

    [LibraryImport("shell32.dll")]
    private static partial void SHChangeNotify(int eventId, uint flags, nint item1, nint item2);
}
