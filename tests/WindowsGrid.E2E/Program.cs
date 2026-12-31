using System.Diagnostics;
using WindowsGrid.Core;

namespace WindowsGrid.E2E;

/// <summary>
/// Starts WindowsGrid and performs the documented gestures on a real window with real input.
/// Takes over the mouse for about two minutes. With a newer build as the third argument it also
/// tests the update, which takes about two minutes more.
/// Usage: WindowsGrid.E2E WindowsGrid.exe [output folder] [newer WindowsGrid.exe]
/// </summary>
internal static class Program
{
    private static readonly Rectangle StartBounds = new(180, 160, 560, 380);
    private static TargetWindow _target = null!;
    private static GridLayout _grid = null!;
    private static string _output = "";
    private static int _failures;

    private static string SizesFile => Path.Combine(_output, "original-sizes.json");

    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Usage: WindowsGrid.E2E <path to WindowsGrid.exe> [output folder] [newer WindowsGrid.exe]");
            return 2;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        _output = Path.GetFullPath(args.Length > 1 ? args[1] : ".");
        Directory.CreateDirectory(_output);

        var work = Screen.PrimaryScreen!.WorkingArea;
        var settings = new Settings { ShowSplash = false, CheckForUpdates = false };
        string config = Path.Combine(_output, "e2e-settings.json");
        settings.Save(config);
        File.Delete(SizesFile);
        _grid = GridLayout.ForMonitor(
            new RectI(work.Left, work.Top, work.Right, work.Bottom),
            settings.Columns, settings.Rows, settings.TransposeOnPortrait);
        Console.WriteLine($"{Environment.OSVersion}, work area {_grid.Area}");

        Console.WriteLine("the settings window speaks every language");
        foreach (var (code, _) in Strings.Languages)
            ShowSettings(args[0], code);

        _target = TargetWindow.Open(StartBounds);
        var bystander = TargetWindow.Open(StartBounds);
        var start = new ProcessStartInfo(args[0]) { ArgumentList = { "--config", config, "--settings" } };
        using var app = Process.Start(start)!;
        try
        {
            Thread.Sleep(4000);
            Desktop.Screenshot(Path.Combine(_output, "settings.png"));
            app.Refresh();
            if (app.MainWindowHandle != 0)
                app.CloseMainWindow();
            Thread.Sleep(500);
            Check("the app keeps running", !app.HasExited);

            Run("plain drag stays a plain drag", PlainDrag);
            Run("right button selects a cell, then resizes", () => SelectAndResize(
                () => Desktop.Button(Desktop.RightDown), () => Desktop.Button(Desktop.RightUp), "overlay.png"));
            Run("space does the same", () => SelectAndResize(
                () => Desktop.Key(Keys.Space, true), () => Desktop.Key(Keys.Space, false), null));
            Run("left ctrl moves along the grid", () => MoveOnGrid(
                () => Desktop.Key(Keys.LControlKey, true), () => Desktop.Key(Keys.LControlKey, false)));
            Run("middle button moves along the grid", () => MoveOnGrid(
                () => Desktop.Button(Desktop.MiddleDown), () => Desktop.Button(Desktop.MiddleUp)));
            Run("escape puts the window back", Escape);
            Run("dragging a border never starts the grid", BorderDrag);
            Run("a maximized window can be placed", FromMaximized);
            Run("a window from before the start returns to its size before the grid", ResetToBeforeGrid);
            Run("a window from before the start returns to its size before Windows Snap", () => ResetToBeforeSnap(bystander));
            Run("a new window returns to the size it opened with", ResetToOriginal);
        }
        finally
        {
            if (!app.HasExited)
                app.Kill();
            bystander.Shut();
            _target.Shut();
        }
        LayoutScenario.Run(Path.GetFullPath(args[0]), _output);
        if (args.Length > 2)
            UpdateScenario.Run(Path.GetFullPath(args[0]), Path.GetFullPath(args[2]), _output);
        Console.WriteLine(_failures == 0 ? "All checks passed." : $"{_failures} checks failed.");
        return _failures == 0 ? 0 : 1;
    }

    /// <summary>Opens the settings window in a language and takes a picture of each tab.</summary>
    private static void ShowSettings(string program, string language)
    {
        string config = Path.Combine(_output, $"settings-{language}.json");
        new Settings { Language = language, ShowSplash = false, CheckForUpdates = false }.Save(config);
        var start = new ProcessStartInfo(program) { ArgumentList = { "--config", config, "--settings" } };
        using var app = Process.Start(start)!;
        try
        {
            Thread.Sleep(3000);
            app.Refresh();
            Strings.Use(language);
            Check($"title: expected {Strings.Settings_Title}, got {app.MainWindowTitle}",
                app.MainWindowTitle == Strings.Settings_Title);
            if (app.MainWindowHandle == 0)
                return;

            // A click on the first tab gives it the focus. Ctrl+Tab then goes through the others.
            var bounds = Desktop.VisibleBounds(app.MainWindowHandle);
            Desktop.MoveTo(new PointI(bounds.Left + 32, bounds.Top + 55));
            Desktop.Button(Desktop.LeftDown);
            Desktop.Button(Desktop.LeftUp);
            for (int tab = 1; tab <= 3; tab++)
            {
                Thread.Sleep(300);
                Desktop.Screenshot(Path.Combine(_output, $"settings-{language}-{tab}.png"));
                Check($"tab {tab} fits on the screen", Desktop.VisibleBounds(app.MainWindowHandle).Bottom
                    <= Screen.PrimaryScreen!.WorkingArea.Bottom);
                Desktop.Key(Keys.LControlKey, true);
                Desktop.Key(Keys.Tab, true);
                Desktop.Key(Keys.Tab, false);
                Desktop.Key(Keys.LControlKey, false);
            }
        }
        finally
        {
            if (!app.HasExited)
                app.Kill();
            app.WaitForExit();
        }
    }

    private static void PlainDrag()
    {
        var before = Desktop.VisibleBounds(_target.WindowHandle);
        var grip = Grab();
        Desktop.MoveTo(new PointI(grip.X + 75, grip.Y + 33));
        Desktop.Button(Desktop.LeftUp);
        var after = Settled();
        Near("bounds", new RectI(before.Left + 75, before.Top + 33, before.Right + 75, before.Bottom + 33), after, 3);
    }

    private static void SelectAndResize(Action press, Action release, string? screenshot)
    {
        Grab();
        press();
        Check("the grid lies above the window", Desktop.IsOverlayAbove(_target.WindowHandle));
        Desktop.MoveTo(Middle(2, 1));
        release();
        Desktop.MoveTo(Middle(8, 4));
        var expected = _grid.BoundsOf(new CellSpan(2, 1, 8, 4));
        Near("live bounds", expected, Settled(), 0);
        Check("the grid still lies above the window", Desktop.IsOverlayAbove(_target.WindowHandle));
        if (screenshot is not null)
            Desktop.Screenshot(Path.Combine(_output, screenshot));
        Desktop.Button(Desktop.LeftUp);
        Near("final bounds", expected, Settled(), 0);
        Check("the target saw no extra input", _target.StrayInputs == 0);

        // The mouse must be back to normal afterwards.
        Desktop.MoveTo(Middle(5, 3));
        Near("bounds after letting go", expected, Settled(), 0);
        Check("no button is stuck", Control.MouseButtons == MouseButtons.None);
    }

    private static void MoveOnGrid(Action press, Action release)
    {
        var before = Desktop.VisibleBounds(_target.WindowHandle);
        var grip = Grab();
        press();
        var goal = _grid.CornerOf(new Cell(4, 2));
        Desktop.MoveTo(new PointI(goal.X + grip.X - before.Left + 6, goal.Y + grip.Y - before.Top + 6));
        release();
        Desktop.Button(Desktop.LeftUp);
        Near("bounds", new RectI(goal.X, goal.Y, goal.X + before.Width, goal.Y + before.Height), Settled(), 0);
        Check("the target saw no extra input", _target.StrayInputs == 0);
    }

    private static void Escape()
    {
        var before = Desktop.VisibleBounds(_target.WindowHandle);
        Grab();
        Desktop.Button(Desktop.RightDown);
        Desktop.MoveTo(Middle(3, 2));
        Desktop.Button(Desktop.RightUp);
        Desktop.MoveTo(Middle(7, 4));
        Desktop.Key(Keys.Escape, true);
        Desktop.Key(Keys.Escape, false);
        Desktop.Button(Desktop.LeftUp);
        Near("bounds", before, Settled(), 0);
    }

    private static void BorderDrag()
    {
        var before = Desktop.VisibleBounds(_target.WindowHandle);
        Desktop.MoveTo(new PointI(before.Right + 1, before.Top + before.Height / 2));
        Desktop.Button(Desktop.LeftDown);
        Desktop.MoveTo(new PointI(before.Right + 61, before.Top + before.Height / 2));
        Desktop.Button(Desktop.RightDown);
        Desktop.Button(Desktop.RightUp);
        Desktop.Button(Desktop.LeftUp);
        var after = Settled();
        Near("bounds", before with { Right = before.Right + 60 }, after, 4);
    }

    private static void FromMaximized()
    {
        _target.Invoke(() => _target.WindowState = FormWindowState.Maximized);
        Thread.Sleep(600);
        var bounds = Desktop.VisibleBounds(_target.WindowHandle);
        Desktop.MoveTo(new PointI(bounds.Left + bounds.Width / 2, bounds.Top + 14));
        Desktop.Button(Desktop.LeftDown);
        Desktop.MoveTo(new PointI(bounds.Left + bounds.Width / 2, bounds.Top + 90));
        Desktop.Button(Desktop.RightDown);
        Desktop.MoveTo(Middle(0, 0));
        Desktop.Button(Desktop.RightUp);
        Desktop.MoveTo(Middle(5, 5));
        Desktop.Button(Desktop.LeftUp);
        Near("bounds", _grid.BoundsOf(new CellSpan(0, 0, 5, 5)), Settled(), 0);
    }

    private static void ResetToBeforeGrid()
    {
        // Every scenario starts at the same bounds, so these are also the ones before the first grid change.
        var before = Desktop.VisibleBounds(_target.WindowHandle);
        PlaceOnGrid();
        PressResetHotkey();
        Near("bounds", before, Settled(), 0);
    }

    /// <summary>For a window that was open before the start and that the grid never touched.</summary>
    private static void ResetToBeforeSnap(TargetWindow window)
    {
        window.Reset(StartBounds with { X = 260, Width = 600 });
        Thread.Sleep(400);
        var before = Desktop.VisibleBounds(window.WindowHandle);
        PressResetHotkey();
        Near("an unknown original changes nothing", before, Settled(window), 0);

        window.Invoke(() => window.WindowState = FormWindowState.Maximized);
        Check("the window is maximized", Settled(window) != before);
        PressResetHotkey();
        Near("bounds after maximizing", before, Settled(window), 0);

        Desktop.Key(Keys.LWin, true);
        Desktop.Key(Keys.Left, true);
        Desktop.Key(Keys.Left, false);
        Desktop.Key(Keys.LWin, false);
        Thread.Sleep(800);
        // Windows may now offer other windows for the other half.
        Desktop.Key(Keys.Escape, true);
        Desktop.Key(Keys.Escape, false);
        window.Invoke(window.Activate);
        Check("the window is snapped", Settled(window) != before);
        PressResetHotkey();
        Near("bounds after Windows Snap", before, Settled(window), 0);
        Check("nothing was stored about it", !File.Exists(SizesFile));
    }

    private static void ResetToOriginal()
    {
        var bounds = StartBounds with { X = 240, Y = 130, Width = 640 };
        var window = TargetWindow.Open(bounds);
        try
        {
            var original = Desktop.VisibleBounds(window.WindowHandle);
            Thread.Sleep(1500);
            Check("the size was stored", File.Exists(SizesFile));

            window.Reset(new Rectangle(400, 300, 420, 300));
            Thread.Sleep(300);
            PressResetHotkey();
            Near("bounds after another size", original, Settled(window), 0);

            window.Invoke(() => window.WindowState = FormWindowState.Maximized);
            Thread.Sleep(600);
            PressResetHotkey();
            Near("bounds after maximizing", original, Settled(window), 0);
        }
        finally
        {
            window.Shut();
        }

        // Reopened at another size, as programs do that remember their last one.
        window = TargetWindow.Open(new Rectangle(420, 260, 500, 320));
        try
        {
            Thread.Sleep(1500);
            PressResetHotkey();
            Near("bounds after reopening", Expected(window, bounds), Settled(window), 0);
        }
        finally
        {
            window.Shut();
        }
    }

    /// <summary>The visible bounds of a window whose outer bounds are given.</summary>
    private static RectI Expected(TargetWindow window, Rectangle outer)
    {
        var visible = Desktop.VisibleBounds(window.WindowHandle);
        var now = window.Invoke(() => window.Bounds);
        return new RectI(outer.Left + visible.Left - now.Left, outer.Top + visible.Top - now.Top,
            outer.Right + visible.Right - now.Right, outer.Bottom + visible.Bottom - now.Bottom);
    }

    private static void PlaceOnGrid()
    {
        Grab();
        Desktop.Button(Desktop.RightDown);
        Desktop.MoveTo(Middle(2, 1));
        Desktop.Button(Desktop.RightUp);
        Desktop.MoveTo(Middle(8, 4));
        Desktop.Button(Desktop.LeftUp);
        Near("bounds on the grid", _grid.BoundsOf(new CellSpan(2, 1, 8, 4)), Settled(), 0);
    }

    private static void PressResetHotkey()
    {
        Desktop.Key(Keys.LControlKey, true);
        Desktop.Key(Keys.LMenu, true);
        Desktop.Key(Keys.Back, true);
        Desktop.Key(Keys.Back, false);
        Desktop.Key(Keys.LMenu, false);
        Desktop.Key(Keys.LControlKey, false);
        Thread.Sleep(700);
    }

    /// <summary>Presses the left button on the title bar and drags a little.</summary>
    /// <returns>The point of the original window that the cursor holds.</returns>
    private static PointI Grab()
    {
        var bounds = Desktop.VisibleBounds(_target.WindowHandle);
        var grip = new PointI(bounds.Left + 150, bounds.Top + 14);
        Desktop.MoveTo(grip);
        Desktop.Button(Desktop.LeftDown);
        Desktop.MoveTo(new PointI(grip.X + 20, grip.Y + 12));
        return grip;
    }

    private static PointI Middle(int column, int row)
    {
        var cell = _grid.BoundsOf(new CellSpan(column, row, column, row));
        return new PointI((cell.Left + cell.Right) / 2, (cell.Top + cell.Bottom) / 2);
    }

    private static RectI Settled(TargetWindow? window = null)
    {
        Thread.Sleep(450);
        return Desktop.VisibleBounds((window ?? _target).WindowHandle);
    }

    private static void Run(string name, Action scenario)
    {
        Console.WriteLine(name);
        _target.Reset(StartBounds);
        Thread.Sleep(400);
        scenario();
    }

    private static void Near(string what, RectI expected, RectI actual, int tolerance) => Check(
        $"{what}: expected {expected}, got {actual}",
        Math.Abs(expected.Left - actual.Left) <= tolerance && Math.Abs(expected.Top - actual.Top) <= tolerance
        && Math.Abs(expected.Right - actual.Right) <= tolerance && Math.Abs(expected.Bottom - actual.Bottom) <= tolerance);

    internal static void Check(string what, bool passed)
    {
        Console.WriteLine($"  {(passed ? "ok  " : "FAIL")} {what}");
        if (passed)
            return;
        _failures++;
        Desktop.Screenshot(Path.Combine(_output, $"failure-{_failures}.png"));
    }
}
