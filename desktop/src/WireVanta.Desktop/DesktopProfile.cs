using System.Globalization;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace WireVanta.Desktop;

internal sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool Maximized);
internal sealed record SavedDesktopProfile(bool CloseToTray, WindowPlacement? Window, string Locale = "en");

internal sealed class DesktopProfile
{
    private const string StartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string EntryName = "WireVanta";
    private readonly string file;
    public SavedDesktopProfile Current { get; private set; }

    public DesktopProfile(string? dataRoot)
    {
        var root = dataRoot ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WireVanta");
        file = Path.Combine(root, "Desktop.json");
        try
        {
            Current = File.Exists(file) && new FileInfo(file).Length < 4096
                ? JsonSerializer.Deserialize<SavedDesktopProfile>(File.ReadAllText(file)) ?? Defaults(dataRoot)
                : Defaults(dataRoot);
            if (Current.Locale is not ("en" or "de" or "tr")) Current = Current with { Locale = DefaultLocale(dataRoot) };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Current = Defaults(dataRoot);
        }
    }

    public static CultureInfo Culture(string locale) => CultureInfo.GetCultureInfo(locale is "de" or "tr" ? locale : "en");

    public bool TrySave(SavedDesktopProfile profile)
    {
        var path = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(path, JsonSerializer.Serialize(profile));
            File.Move(path, file, overwrite: true);
            Current = profile;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(path); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }

    public static (bool Available, bool Enabled) ReadStartup()
    {
        if (!FirewallElevation.IsInstalledImage()) return (false, false);
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(StartupKey);
            var value = key?.GetValue(EntryName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            var own = string.Equals(value as string, StartupCommand(), StringComparison.Ordinal);
            return (value is null || own, own);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return (false, false);
        }
    }

    public static bool TrySetStartup(bool enabled)
    {
        if (!FirewallElevation.IsInstalledImage()) return false;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(StartupKey);
            var existing = key.GetValue(EntryName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            var own = string.Equals(existing as string, StartupCommand(), StringComparison.Ordinal);
            if (existing is not null && !own) return false;
            if (enabled && !own) key.SetValue(EntryName, StartupCommand(), RegistryValueKind.String);
            if (!enabled && own) key.DeleteValue(EntryName, throwOnMissingValue: false);
            return ReadStartup().Enabled == enabled;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return false;
        }
    }

    private static string StartupCommand() => $"\"{Environment.ProcessPath}\" --start-minimized";
    private static SavedDesktopProfile Defaults(string? dataRoot) => new(false, null, DefaultLocale(dataRoot));

    private static string DefaultLocale(string? dataRoot)
    {
        if (dataRoot is null && FirewallElevation.IsInstalledImage())
        {
            try
            {
                using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var product = machine.OpenSubKey(@"Software\WireVanta");
                if (product?.GetValue("InstallLanguage") is int language && language is 1033 or 1031 or 1055)
                    return language == 1055 ? "tr" : language == 1031 ? "de" : "en";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        }
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "tr" or "de" ?
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName : "en";
    }
}
