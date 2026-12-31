namespace WindowsGrid.Core;

/// <summary>
/// The program file during an update. The new version replaces it by two renames in one folder, so
/// there is no moment in which the file is only half written.
/// </summary>
public sealed class ProgramFile(string path)
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);
    private const int Attempts = 20;

    public string Path { get; } = path;

    /// <summary>The downloaded new version. It runs from here while it replaces the old one.</summary>
    public string Download { get; } = System.IO.Path.ChangeExtension(path, ".update.exe");

    /// <summary>The version before the update.</summary>
    public string Previous { get; } = path + ".old";

    private string Incoming => Path + ".new";

    /// <summary>Puts a copy of the new version in place and keeps the old one as <see cref="Previous"/>.</summary>
    /// <remarks>If this throws, the old version is in place.</remarks>
    public void Replace(string newVersion)
    {
        try
        {
            Retry(() => File.Copy(newVersion, Incoming, overwrite: true));
            Retry(() => File.Move(Path, Previous, overwrite: true));
            try
            {
                Retry(() => File.Move(Incoming, Path));
            }
            catch
            {
                RollBack();
                throw;
            }
        }
        catch
        {
            TryDelete(Incoming);
            throw;
        }
    }

    /// <summary>Puts the old version back.</summary>
    public void RollBack() => Retry(() => File.Move(Previous, Path, overwrite: true));

    /// <summary>Removes what an update leaves behind.</summary>
    /// <returns>False when a file is still in use.</returns>
    public bool CleanUp(bool keepPrevious) =>
        TryDelete(Download) & TryDelete(Incoming) & (keepPrevious || TryDelete(Previous));

    private static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // A virus scanner or a program that is just closing can hold a file for a moment.
    private static void Retry(Action action)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                action();
                return;
            }
            catch (Exception e) when (attempt < Attempts && e is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(RetryDelay);
            }
        }
    }
}
