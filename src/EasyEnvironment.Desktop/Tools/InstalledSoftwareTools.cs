using Microsoft.Win32;
using EasyEnvironment.Desktop.Models;
using System.IO;
using System.Security;

namespace Peter28.Tools;

public static class InstalledSoftwareTools
{
    public static void Collect(InventorySnapshot snapshot, CancellationToken token)
    {
        foreach (var hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var uninstall = root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
                if (uninstall == null) continue;
                foreach (var keyName in uninstall.GetSubKeyNames())
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        using var key = uninstall.OpenSubKey(keyName);
                        if (key == null) continue;
                        string Read(string name) => key.GetValue(name)?.ToString() ?? "";
                        var name = Read("DisplayName");
                        var location = Read("InstallLocation").Trim().Trim('"');
                        if (string.IsNullOrWhiteSpace(name) || Read("SystemComponent") == "1" || ScanPathTools.IsSteamGame(keyName, location, Read("UninstallString"))) continue;
                        if (snapshot.Options.Roots.Length > 0 && !ScanPathTools.IsWithin(location, snapshot.Options.Roots)
                            && !(string.IsNullOrWhiteSpace(location) && snapshot.Options.IncludeUnknownLocations)) continue;
                        snapshot.Items.Add(new InventoryItem { Name = name, Version = Read("DisplayVersion"), Publisher = Read("Publisher"), Location = location,
                            Category = DevelopmentTools.IsDevelopment(name) ? "开发环境" : "软件", Scope = $"{hive}/{view}", Source = "卸载注册表", Evidence = keyName });
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
                    { snapshot.Warnings.Add($"注册表项目不可读：{hive}/{view}/{keyName}：{ex.Message}"); }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
            { snapshot.Warnings.Add($"注册表来源不可读：{hive}/{view}：{ex.Message}"); }
        }
    }
}
