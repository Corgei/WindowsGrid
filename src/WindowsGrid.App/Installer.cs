using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace WindowsGrid.App;

/// <summary>Installs the single-file program for the current user. No administrator rights needed.</summary>
internal static class Installer
{
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\WindowsGrid";

    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "WindowsGrid");

    private static readonly string Target = Path.Combine(Folder, "WindowsGrid.exe");

    private static readonly string Shortcut = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Programs), "WindowsGrid.lnk");

    public static bool IsInstalledCopy =>
        string.Equals(AppPaths.Executable, Target, StringComparison.OrdinalIgnoreCase);

    /// <summary>A development build has its libraries beside it and cannot be copied as one file.</summary>
    public static bool CanInstall =>
        !IsInstalledCopy && !File.Exists(Path.ChangeExtension(AppPaths.Executable, ".dll"));

    /// <summary>Copies the program and returns the path of the installed copy.</summary>
    public static string Install()
    {
        Directory.CreateDirectory(Folder);
        File.Copy(AppPaths.Executable, Target, overwrite: true);
        string settings = Path.Combine(Folder, "settings.json");
        if (!File.Exists(settings) && File.Exists(AppPaths.SettingsFile))
            File.Copy(AppPaths.SettingsFile, settings);
        CreateShortcut();

        using var key = Registry.CurrentUser.CreateSubKey(UninstallKey);
        key.SetValue("DisplayName", "WindowsGrid");
        key.SetValue("DisplayIcon", Target);
        key.SetValue("DisplayVersion", App.CurrentVersion.ToString(3));
        key.SetValue("InstallLocation", Folder);
        key.SetValue("UninstallString", $"\"{Target}\" --uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        return Target;
    }

    public static void Uninstall()
    {
        if (SystemOptions.StartWithWindows)
            SystemOptions.StartWithWindows = false;
        File.Delete(Shortcut);
        Registry.CurrentUser.DeleteSubKey(UninstallKey, throwOnMissingSubKey: false);
        if (!IsInstalledCopy)
            return;

        // A running program cannot delete itself, so a short command does it after exit. It names
        // each file, and rmdir only removes the folder when nothing else is left in it.
        string files = string.Join(' ', new[] { "WindowsGrid.exe", "settings.json", "WindowsGrid.log" }
            .Select(name => $"\"{Path.Combine(Folder, name)}\""));
        Process.Start(new ProcessStartInfo("cmd.exe",
            $"/d /c \"timeout /t 3 /nobreak >nul & del /q {files} & rmdir \"{Folder}\"\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = Path.GetTempPath(),
        });
    }

    private static void CreateShortcut()
    {
        var type = Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!;
        dynamic shell = Activator.CreateInstance(type)!;
        dynamic link = shell.CreateShortcut(Shortcut);
        link.TargetPath = Target;
        link.WorkingDirectory = Folder;
        link.Description = "WindowsGrid";
        link.Save();
    }
}
