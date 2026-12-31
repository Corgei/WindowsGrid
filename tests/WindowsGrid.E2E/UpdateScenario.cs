using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using WindowsGrid.Core;

namespace WindowsGrid.E2E;

/// <summary>Updates a copy of the program from a server on this computer that stands in for GitHub.</summary>
internal static class UpdateScenario
{
    private const string Server = "http://localhost:47615/";
    private const string Tag = "v99.0";
    private static readonly Version NewVersion = new(99, 0);

    public static void Run(string oldProgram, string newProgram, string output)
    {
        Strings.Use("en");
        using var server = Serve(File.ReadAllBytes(newProgram));
        InFolder("an update replaces the program", oldProgram, output, "update", Succeed);
        InFolder("an update that does not start is undone", oldProgram, output, "rollback", RollBack);
    }

    private static void Succeed(ProgramFile program, string config, byte[] oldHash)
    {
        string settings = File.ReadAllText(config);
        StartUpdate(program, config);
        Check("the new version runs", WaitFor(60, () => Running(program) is { } p && IsNew(program) && !p.HasExited));
        Check("the download is removed", WaitFor(15, () => !File.Exists(program.Download)));
        Check("the previous version is kept", Hash(program.Previous).SequenceEqual(oldHash));
        Check("the settings are unchanged", File.ReadAllText(config) == settings);
        Check("exactly one copy runs", Process.GetProcessesByName("WindowsGrid").Length == 1);

        Stop(program);
        Start(program, "--config", config);
        Check("the next start removes the previous version", WaitFor(15, () => !File.Exists(program.Previous)));
    }

    private static void RollBack(ProgramFile program, string config, byte[] oldHash)
    {
        // While this test holds the lock, a new copy only says that WindowsGrid is already running.
        using var single = new Mutex(false, @"Local\WindowsGrid.SingleInstance");
        StartUpdate(program, config);
        bool locked;
        try
        {
            locked = single.WaitOne(TimeSpan.FromSeconds(60));
        }
        catch (AbandonedMutexException)
        {
            locked = true;
        }
        Check("the old version closed", locked);
        Check("the new version was put in place", WaitFor(30, () => IsNew(program)));
        bool undone = WaitFor(90, () => !File.Exists(program.Previous));
        single.ReleaseMutex();
        Check("the old version is back", undone && Hash(program.Path).SequenceEqual(oldHash));
        Thread.Sleep(5000);
        Check("the old version runs", Running(program) is { HasExited: false }
            && Desktop.FindWindow("WindowsGrid") == 0);
        Check("the download is removed", WaitFor(15, () => !File.Exists(program.Download)));
    }

    private static void StartUpdate(ProgramFile program, string config)
    {
        Start(program, "--config", config, "--check-updates", "--update-source", Server);
        nint window = 0;
        Check("the update is offered", WaitFor(20, () => (window = Desktop.FindWindow(Strings.Update_Title)) != 0));
        if (window == 0)
            return;
        Thread.Sleep(500);
        Desktop.Screenshot(Path.Combine(Path.GetDirectoryName(config)!, "offer.png"));
        // A click on the title gives the window the focus, and Enter presses the default button.
        var bounds = Desktop.VisibleBounds(window);
        Desktop.MoveTo(new PointI(bounds.Left + 150, bounds.Top + 14));
        Desktop.Button(Desktop.LeftDown);
        Desktop.Button(Desktop.LeftUp);
        Desktop.Key(Keys.Enter, true);
        Desktop.Key(Keys.Enter, false);
    }

    private static void InFolder(
        string name, string oldProgram, string output, string id, Action<ProgramFile, string, byte[]> scenario)
    {
        Console.WriteLine(name);
        string folder = Path.Combine(output, id);
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
        Directory.CreateDirectory(folder);
        var program = new ProgramFile(Path.Combine(folder, "WindowsGrid.exe"));
        string config = Path.Combine(folder, "my-settings.json");
        File.Copy(oldProgram, program.Path);
        new Settings { Language = "en", ShowSplash = false, CheckForUpdates = false, Columns = 7 }.Save(config);
        try
        {
            scenario(program, config, Hash(oldProgram));
        }
        finally
        {
            Stop(program);
            foreach (string file in (string[])["WindowsGrid.log", "offer.png"])
            {
                if (File.Exists(Path.Combine(folder, file)))
                    File.Copy(Path.Combine(folder, file), Path.Combine(output, $"{id}-{file}"), overwrite: true);
            }
            Directory.Delete(folder, recursive: true);
        }
    }

    private static HttpListener Serve(byte[] program)
    {
        string release = $$"""
            {"tag_name":"{{Tag}}","assets":[{"name":"{{UpdateChecker.FileName}}","size":{{program.Length}},
            "digest":"sha256:{{Convert.ToHexStringLower(SHA256.HashData(program))}}"}]}
            """;
        var listener = new HttpListener { Prefixes = { Server } };
        listener.Start();
        new Thread(() =>
        {
            try
            {
                while (true)
                {
                    var context = listener.GetContext();
                    string path = context.Request.Url!.AbsolutePath;
                    byte[] body = path.EndsWith("/releases/latest") ? System.Text.Encoding.UTF8.GetBytes(release)
                        : path.EndsWith($"/releases/download/{Tag}/{UpdateChecker.FileName}") ? program : [];
                    context.Response.StatusCode = body.Length > 0 ? 200 : 404;
                    context.Response.ContentLength64 = body.Length;
                    context.Response.OutputStream.Write(body);
                    context.Response.Close();
                }
            }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException)
            {
                // The test is over.
            }
        })
        { IsBackground = true }.Start();
        return listener;
    }

    private static void Start(ProgramFile program, params string[] arguments) =>
        Process.Start(new ProcessStartInfo(program.Path, arguments) { UseShellExecute = false })!.Dispose();

    /// <summary>The process that runs from the program file.</summary>
    private static Process? Running(ProgramFile program) =>
        Process.GetProcessesByName("WindowsGrid").FirstOrDefault(p => PathOf(p) == program.Path);

    private static string? PathOf(Process process)
    {
        try
        {
            return process.MainModule?.FileName;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }

    private static void Stop(ProgramFile program)
    {
        string folder = Path.GetDirectoryName(program.Path)!;
        foreach (var process in Process.GetProcesses())
        {
            if (!process.ProcessName.StartsWith("WindowsGrid") || PathOf(process)?.StartsWith(folder) != true)
                continue;
            process.Kill();
            process.WaitForExit();
        }
        Thread.Sleep(300);
    }

    private static bool IsNew(ProgramFile program)
    {
        try
        {
            return UpdateChecker.TryParseTag(FileVersionInfo.GetVersionInfo(program.Path).ProductVersion, out var version)
                && version.Major == NewVersion.Major;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
    }

    private static byte[] Hash(string path)
    {
        if (!File.Exists(path))
            return [];
        using var stream = File.OpenRead(path);
        return SHA256.HashData(stream);
    }

    private static bool WaitFor(int seconds, Func<bool> condition)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < seconds)
        {
            if (condition())
                return true;
            Thread.Sleep(50);
        }
        return condition();
    }

    private static void Check(string what, bool passed) => Program.Check(what, passed);
}
