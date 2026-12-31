namespace WindowsGrid.Core;

internal static class AtomicFile
{
    /// <summary>Writes beside the target and swaps, so that a crash cannot leave half a file.</summary>
    public static void WriteAllText(string path, string text)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, text);
        File.Move(temp, path, overwrite: true);
    }
}
