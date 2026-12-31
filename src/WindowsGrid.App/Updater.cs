using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>
/// Replaces the program with a newer version.
/// <para>
/// The new version does the work itself, from a second file beside the program. The old one only
/// closes after the new one has proved that it runs. The new one then swaps the files, starts the
/// program and waits for a sign of life. If none comes, it puts the old version back.
/// </para>
/// </summary>
internal static class Updater
{
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(40);
    private static readonly TimeSpan ExitTimeout = TimeSpan.FromSeconds(30);

    private static readonly ProgramFile Program = new(AppPaths.Executable);

    public static bool CanUpdate => Installer.IsSingleFile && AppPaths.IsProgramFolderWritable;

    /// <summary>Downloads, checks and starts the new version. This program must then exit.</summary>
    /// <param name="passOn">Arguments that the new version needs too.</param>
    /// <exception cref="UpdateException">Nothing was changed.</exception>
    public static async Task PrepareAsync(
        HttpClient http, UpdateResult update, string[] passOn, IProgress<double> progress, CancellationToken cancel)
    {
        try
        {
            await new UpdateDownloader(http, StallTimeout)
                .DownloadAsync(update.File!, Program.Download, progress, cancel);
            string? version = FileVersionInfo.GetVersionInfo(Program.Download).ProductVersion;
            if (!UpdateChecker.TryParseTag(version, out var downloaded) || downloaded != update.Latest)
                throw new UpdateException(Strings.Update_WrongVersion);
            cancel.ThrowIfCancellationRequested();

            using var process = await Task.Run(() => StartAndWait(Program.Download,
                ["--apply-update", Program.Path, "--wait-for", Environment.ProcessId.ToString(), .. passOn]), CancellationToken.None);
            if (process is null)
                throw new UpdateException(Strings.Update_NotStarted);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException
            or TimeoutException or UnauthorizedAccessException or OperationCanceledException or UpdateException)
        {
            Program.CleanUp(keepPrevious: true);
            if (e is OperationCanceledException && cancel.IsCancellationRequested)
                throw;
            Log.Write(e);
            throw e as UpdateException ?? new UpdateException(e.Message);
        }
    }

    /// <summary>The part of the new version: swaps the files after the old version has closed.</summary>
    public static void Apply(string target, int oldProcess, string signal, string[] passOn)
    {
        using (var old = FindProcess(oldProcess))
        {
            SignalStarted(signal);
            if (old?.WaitForExit(ExitTimeout) == false)
            {
                Log.Write("Update stopped: the old version did not close.");
                return;
            }
        }

        var program = new ProgramFile(target);
        try
        {
            program.Replace(AppPaths.Executable);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write(e);
            Start(target, ["--update-failed", "--no-splash", .. passOn]);
            return;
        }

        using var started = StartAndWait(target, ["--updated", "--no-splash", .. passOn]);
        if (started is not null)
            return;
        Log.Write("Update undone: the new version did not start.");
        try
        {
            program.RollBack();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write(e);
        }
        Start(target, ["--update-failed", "--no-splash", .. passOn]);
    }

    /// <summary>Tells the process that started this one that everything works.</summary>
    public static void SignalStarted(string name)
    {
        if (EventWaitHandle.TryOpenExisting(name, out var signal))
        {
            using (signal)
                signal.Set();
        }
    }

    /// <summary>Removes the files of an earlier update.</summary>
    /// <param name="keepPrevious">Keep the version before the update until the next start.</param>
    public static async Task CleanUpAsync(bool keepPrevious)
    {
        // The updater may still be closing.
        for (int attempt = 0; attempt < 20 && !Program.CleanUp(keepPrevious); attempt++)
            await Task.Delay(500);
    }

    /// <returns>The process once it has signalled, or null. A process that does not signal is ended.</returns>
    private static Process? StartAndWait(string program, string[] arguments)
    {
        string name = $@"Local\WindowsGrid.Update.{Guid.NewGuid():N}";
        using var signal = new EventWaitHandle(false, EventResetMode.ManualReset, name);
        var process = Start(program, [.. arguments, "--signal", name]);
        if (process is null)
            return null;
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < StartTimeout)
        {
            if (signal.WaitOne(100))
                return process;
            if (process.HasExited)
                break;
        }
        try
        {
            process.Kill();
            process.WaitForExit(ExitTimeout);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
            Log.Write(e);
        }
        process.Dispose();
        return null;
    }

    private static Process? Start(string program, string[] arguments)
    {
        try
        {
            return Process.Start(new ProcessStartInfo(program, arguments) { UseShellExecute = false });
        }
        catch (Win32Exception e)
        {
            // For example a file that is no program, or one that a security policy blocks.
            Log.Write(e);
            return null;
        }
    }

    private static Process? FindProcess(int id)
    {
        try
        {
            return Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}

internal sealed class UpdateException(string message) : Exception(message);
