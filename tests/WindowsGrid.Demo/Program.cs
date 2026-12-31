using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using WindowsGrid.Core;
using WindowsGrid.E2E;

namespace WindowsGrid.Demo;

/// <summary>
/// Records the released program while real input arranges real windows, for the public demo.
/// Usage: WindowsGrid.Demo WindowsGrid.exe ffmpeg.exe [output folder]
/// </summary>
internal static class Program
{
    private static readonly List<string> Events = [];
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static string _output = "", _program = "";
    private static GridLayout _grid = null!;

    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern nint FindWindowW(string? c, string? t);
    [DllImport("user32")] private static extern int MoveWindow(nint h, int x, int y, int w, int hh, int repaint);
    [DllImport("user32")] private static extern int PostMessageW(nint h, uint m, nint w, nint l);
    [DllImport("user32")] private static extern int SetForegroundWindow(nint h);

    [DllImport("user32")] private static extern int SystemParametersInfoW(uint a, uint p, nint v, uint f);

    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        _program = Path.GetFullPath(args[0]);
        _output = Path.GetFullPath(args.Length > 2 ? args[2] : ".");
        Directory.CreateDirectory(_output);
        try
        {
            Record(args[1]);
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            Desktop.Screenshot(Path.Combine(_output, "failure.png"));
            return 1;
        }
        finally
        {
            File.WriteAllLines(Path.Combine(_output, "events.txt"), Events);
        }
    }

    private static void Record(string ffmpeg)
    {
        var work = Screen.PrimaryScreen!.WorkingArea;
        _grid = GridLayout.ForMonitor(new RectI(work.Left, work.Top, work.Right, work.Bottom), 12, 6, true);

        string folder = @"C:\Demo\Projects";
        foreach (string name in new[] { "Budget", "Design", "Meeting notes", "Photos", "Presentations", "Reports" })
            Directory.CreateDirectory(Path.Combine(folder, name));
        string notes = @"C:\Demo\Notes.txt";
        File.WriteAllText(notes, "Today\r\n\r\n- Review the project plan\r\n- Reply to the design team\r\n- Prepare the weekly report\r\n");

        // Windows 11 moves whole windows. The server edition shows only a frame unless told otherwise.
        SystemParametersInfoW(0x25, 1, 0, 2);
        var stage = Backdrop.Open(work);

        // The programs keep these places, so this is where they open during the recording.
        Windows.Clear();
        OpenAll(folder, notes);
        Place(Windows["files"], new Rectangle(80, 110, 820, 520));
        Place(Windows["notes"], new Rectangle(880, 80, 620, 340));
        Place(Windows["paint"], new Rectangle(680, 445, 760, 370));
        Thread.Sleep(700);
        foreach (nint w in Windows.Values)
            PostMessageW(w, 0x10, 0, 0);
        Thread.Sleep(2500);

        File.Delete(Path.Combine(_output, "original-sizes.json"));
        var app = Start("en", false);
        Thread.Sleep(3000);
        OpenAll(folder, notes);
        Thread.Sleep(3000);
        Desktop.Jump(300, 760);

        var info = new ProcessStartInfo(ffmpeg)
        {
            RedirectStandardInput = true,
            Arguments = "-y -loglevel warning -f gdigrab -framerate 30 -draw_mouse 1 -i desktop -c:v libx264 " +
                $"-preset ultrafast -crf 14 -pix_fmt yuv420p \"{Path.Combine(_output, "desktop.mkv")}\"",
        };
        using var recorder = Process.Start(info)!;
        Thread.Sleep(2500);
        stage.Flash();
        Log("sync");
        Thread.Sleep(1200);

        var original = Windows.ToDictionary(w => w.Key, w => Desktop.VisibleBounds(w.Value));

        // First window, slowly, step by step.
        Log("scene place");
        Log("say 1. Drag a window by its title bar");
        var files = Desktop.VisibleBounds(Windows["files"]);
        var grip = new PointI(files.Right - 330, files.Top + 18);
        Glide(grip, 900);
        Press("L", Desktop.LeftDown);
        Glide(new PointI(grip.X - 60, grip.Y + 50), 900);
        Thread.Sleep(500);
        Log("say 2. Hold the right button and point at the first cell");
        Thread.Sleep(500);
        Press("R", Desktop.RightDown);
        Glide(Middle(0, 0), 1500);
        Thread.Sleep(700);
        Log("say 3. Release the right button and drag to the last cell");
        Thread.Sleep(400);
        Release("R", Desktop.RightUp);
        Glide(Middle(5, 5), 1900);
        Thread.Sleep(900);
        Log("say 4. Let go: the window fits the grid");
        Release("L", Desktop.LeftUp);
        Thread.Sleep(1800);

        Log("say The grid lies on top, so you always see the cells");
        Arrange(Windows["notes"], 6, 0, 11, 2, 260);
        Thread.Sleep(500);
        Log("say Repeat for the next window");
        Arrange(Windows["paint"], 6, 3, 11, 5, 300);
        Thread.Sleep(2200);
        Desktop.Screenshot(Path.Combine(_output, "arranged.png"));

        Log("scene reset");
        Log("say Ctrl+Alt+Backspace returns a window to its original size");
        Thread.Sleep(900);
        foreach (string name in new[] { "paint", "notes", "files" })
        {
            var b = Desktop.VisibleBounds(Windows[name]);
            Glide(name == "files" ? new PointI(b.Right - 330, b.Top + 18) : new PointI(b.Left + 260, b.Top + 14), 650);
            Press("L", Desktop.LeftDown);
            Release("L", Desktop.LeftUp);
            Thread.Sleep(300);
            Log("down K");
            Desktop.Key(Keys.LControlKey, true);
            Desktop.Key(Keys.LMenu, true);
            Desktop.Key(Keys.Back, true);
            Thread.Sleep(250);
            Desktop.Key(Keys.Back, false);
            Desktop.Key(Keys.LMenu, false);
            Desktop.Key(Keys.LControlKey, false);
            Log("up K");
            Thread.Sleep(1100);
            if (Desktop.VisibleBounds(Windows[name]) != original[name])
                throw new InvalidOperationException($"{name}: {Desktop.VisibleBounds(Windows[name])}, not {original[name]}");
        }
        Thread.Sleep(900);
        Log("end reset");
        app.Kill();
        app.WaitForExit();

        foreach (string language in new[] { "en", "vi" })
        {
            app = Start(language, true);
            Thread.Sleep(3500);
            app.Refresh();
            SetForegroundWindow(app.MainWindowHandle);
            var b = Desktop.VisibleBounds(app.MainWindowHandle);
            Desktop.Jump(b.Left + 300, b.Bottom + 30);
            Thread.Sleep(500);
            Log("scene settings-" + language);
            Log(language == "en" ? "say Choose the grid size, colors, mouse buttons and keys" : "say Interface in English and Vietnamese");
            Thread.Sleep(language == "en" ? 1800 : 2500);
            // The second tab holds the mouse buttons and keys.
            Glide(new PointI(b.Left + (language == "en" ? 85 : 85), b.Top + 55), 600);
            Press("L", Desktop.LeftDown);
            Release("L", Desktop.LeftUp);
            Thread.Sleep(2300);
            Log("end settings-" + language);
            Desktop.Screenshot(Path.Combine(_output, $"settings-{language}.png"));
            app.Kill();
            app.WaitForExit();
        }
        recorder.StandardInput.Write('q');
        recorder.StandardInput.Flush();
        recorder.WaitForExit(20000);
    }

    private static readonly Dictionary<string, nint> Windows = [];

    private static void OpenAll(string folder, string notes)
    {
        Process.Start("mspaint.exe");
        Windows["paint"] = WaitFor("MSPaintApp", null);
        Process.Start("notepad.exe", notes);
        Windows["notes"] = WaitFor("Notepad", null);
        Process.Start("explorer.exe", folder);
        Windows["files"] = WaitFor("CabinetWClass", null);
        Thread.Sleep(1500);
    }

    private static nint WaitFor(string? type, string? title)
    {
        for (int i = 0; i < 100; i++)
        {
            if (FindWindowW(type, title) is not 0 and var window)
            {
                Thread.Sleep(800);
                return window;
            }
            Thread.Sleep(200);
        }
        throw new InvalidOperationException($"No window {type} {title}");
    }

    private static void Place(nint window, Rectangle r) => MoveWindow(window, r.X, r.Y, r.Width, r.Height, 1);

    private static Process Start(string language, bool settingsWindow)
    {
        string config = Path.Combine(_output, "demo-settings.json");
        new Settings { Language = language, ShowSplash = false, CheckForUpdates = false }.Save(config);
        var start = new ProcessStartInfo(_program) { ArgumentList = { "--config", config } };
        if (settingsWindow)
            start.ArgumentList.Add("--settings");
        return Process.Start(start)!;
    }

    private static void Arrange(nint window, int c1, int r1, int c2, int r2, int grab)
    {
        var b = Desktop.VisibleBounds(window);
        var grip = new PointI(b.Left + grab, b.Top + 14);
        Glide(grip, 800);
        Press("L", Desktop.LeftDown);
        Glide(new PointI(grip.X + 40, grip.Y + 30), 400);
        Press("R", Desktop.RightDown);
        Glide(Middle(c1, r1), 800);
        Release("R", Desktop.RightUp);
        Glide(Middle(c2, r2), 1000);
        Thread.Sleep(400);
        Release("L", Desktop.LeftUp);
        Thread.Sleep(400);
    }

    private static void Press(string name, uint flag) { Log("down " + name); Desktop.Button(flag); }

    private static void Release(string name, uint flag) { Log("up " + name); Desktop.Button(flag); }

    /// <summary>Moves like a hand: starts and stops gently.</summary>
    private static void Glide(PointI to, int milliseconds)
    {
        var from = Cursor.Position;
        var time = Stopwatch.StartNew();
        while (time.ElapsedMilliseconds < milliseconds)
        {
            double t = (double)time.ElapsedMilliseconds / milliseconds;
            t = t * t * (3 - 2 * t);
            Desktop.Jump((int)(from.X + (to.X - from.X) * t), (int)(from.Y + (to.Y - from.Y) * t));
            Thread.Sleep(10);
        }
        Desktop.Jump(to.X, to.Y);
        Thread.Sleep(60);
    }

    private static PointI Middle(int column, int row)
    {
        var cell = _grid.BoundsOf(new CellSpan(column, row, column, row));
        return new PointI((cell.Left + cell.Right) / 2, (cell.Top + cell.Bottom) / 2);
    }

    private static void Log(string what) => Events.Add($"{Clock.ElapsedMilliseconds} {what}");
}

/// <summary>A plain background that covers the desktop of the recording machine.</summary>
internal sealed class Backdrop : Form
{
    private bool _flash;

    private Backdrop(Rectangle bounds)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        Bounds = bounds;
        DoubleBuffered = true;
    }

    protected override bool ShowWithoutActivation => true;

    public static Backdrop Open(Rectangle bounds)
    {
        Backdrop form = null!;
        using var ready = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            form = new Backdrop(bounds);
            form.Shown += (_, _) => ready.Set();
            Application.Run(form);
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        return form;
    }

    /// <summary>Marks a moment in the recording.</summary>
    public void Flash()
    {
        Invoke(() => { _flash = true; Refresh(); });
        Thread.Sleep(500);
        Invoke(() => { _flash = false; Refresh(); });
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_flash)
        {
            e.Graphics.Clear(Color.Magenta);
            return;
        }
        using var brush = new LinearGradientBrush(ClientRectangle, Color.FromArgb(22, 64, 110), Color.FromArgb(96, 170, 214), 35f);
        e.Graphics.FillRectangle(brush, ClientRectangle);
    }
}
