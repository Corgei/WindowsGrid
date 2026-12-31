using System.IO;

namespace WindowsGrid.App;

/// <summary>Where the program and its data live.</summary>
internal static class AppPaths
{
    public static string Executable { get; } = Environment.ProcessPath!;

    /// <summary>
    /// Settings stay beside the program, which keeps it portable. When that folder is read-only
    /// they go to the user's application data.
    /// </summary>
    public static string DataFolder { get; } = FindDataFolder();

    /// <summary>True when the program can replace its own file.</summary>
    public static bool IsProgramFolderWritable { get; } = DataFolder == Path.GetDirectoryName(Executable);

    public static string SettingsFile { get; set; } = Path.Combine(DataFolder, "settings.json");
    public static string SizesFile => Path.Combine(Path.GetDirectoryName(SettingsFile)!, SizesFileName);
    public const string SizesFileName = "original-sizes.json";
    public static string LayoutsFile => Path.Combine(Path.GetDirectoryName(SettingsFile)!, LayoutsFileName);
    public const string LayoutsFileName = "layouts.json";
    public static string LogFile { get; } = Path.Combine(DataFolder, "WindowsGrid.log");

    private static string FindDataFolder()
    {
        string beside = Path.GetDirectoryName(Executable)!;
        try
        {
            string probe = Path.Combine(beside, $".write-test-{Environment.ProcessId}");
            using (File.Create(probe, 1, FileOptions.DeleteOnClose))
            {
            }
            return beside;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WindowsGrid");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }
}
