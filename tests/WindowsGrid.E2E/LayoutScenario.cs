using System.Diagnostics;
using System.Windows.Automation;
using WindowsGrid.Core;

namespace WindowsGrid.E2E;

/// <summary>Saves a window layout, restores it, undoes that, and restores it for reopened windows.</summary>
internal static class LayoutScenario
{
    private const string Alpha = "Alpha report - E2E", Beta = "Beta notes - E2E", Large = "Large - E2E", Small = "Small - E2E";

    private static readonly Rectangle AlphaPlace = new(100, 80, 420, 300), BetaPlace = new(530, 90, 380, 340),
        LargePlace = new(200, 200, 400, 300), SmallPlace = new(260, 240, 400, 300);

    public static void Run(string program, string output)
    {
        Console.WriteLine("window layouts");
        string layouts = Path.Combine(output, "layouts.json");
        File.Delete(layouts);
        string config = Path.Combine(output, "layout-settings.json");
        new Settings { Language = "en", ShowSplash = false, CheckForUpdates = false }.Save(config);

        var alpha = TargetWindow.Open(AlphaPlace, Alpha);
        var beta = TargetWindow.Open(BetaPlace, Beta);
        var large = TargetWindow.Open(LargePlace, Large);
        var small = TargetWindow.Open(SmallPlace, Small);
        large.Invoke(() => large.WindowState = FormWindowState.Maximized);
        small.Invoke(() => small.WindowState = FormWindowState.Minimized);
        Thread.Sleep(700);
        var (alphaSaved, betaSaved) = (Bounds(alpha), Bounds(beta));

        using var app = Process.Start(new ProcessStartInfo(program)
        {
            ArgumentList = { "--config", config, "--save-layout" },
        })!;
        try
        {
            var dialog = Find(AutomationElement.RootElement, app, Strings.Resources.GetString("Layout_SaveTitle")!);
            Desktop.Screenshot(Path.Combine(output, "save-layout.png"));
            var save = Find(dialog, app, Strings.Resources.GetString("Settings_Save")!);
            ((InvokePattern)save.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            Thread.Sleep(1500);
            Program.Check("the layout was saved", File.Exists(layouts));
            string content = File.ReadAllText(layouts);
            Program.Check("the file shows no window title", content.Contains("\"title\"") && !content.Contains("Alpha"));

            alpha.Reset(new Rectangle(300, 260, 500, 320));
            beta.Reset(new Rectangle(40, 200, 500, 320));
            large.Reset(new Rectangle(350, 100, 440, 330));
            small.Reset(new Rectangle(120, 120, 440, 330));
            Thread.Sleep(500);
            var mixed = new[] { alpha, beta, large, small }.Select(Bounds).ToArray();
            PressLayoutHotkey();
            Same("first window", alphaSaved, Bounds(alpha));
            Same("second window", betaSaved, Bounds(beta));
            Program.Check("the third window is maximized", State(large) == FormWindowState.Maximized);
            Program.Check("the fourth window is minimized", State(small) == FormWindowState.Minimized);
            Desktop.Screenshot(Path.Combine(output, "layout-restored.png"));

            Click(app, "Tray_Layouts", output, null);
            Click(app, "Tray_UndoLayout", output, "layout-menu.png");
            Thread.Sleep(3000);
            foreach (var (window, bounds) in new[] { alpha, beta, large, small }.Zip(mixed))
                Same($"undo of {window.Invoke(() => window.Text)}", bounds, Bounds(window));

            // Reopened windows are new to Windows, and here they also come in another order.
            alpha.Shut();
            beta.Shut();
            alpha = TargetWindow.Open(new Rectangle(330, 300, 460, 310), Alpha);
            beta = TargetWindow.Open(new Rectangle(60, 220, 460, 310), "*" + Beta);
            Thread.Sleep(500);
            PressLayoutHotkey();
            Same("first window after reopening", alphaSaved, Bounds(alpha));
            Same("second window after reopening", betaSaved, Bounds(beta));
        }
        catch (Exception e) when (e is TimeoutException or IOException or ElementNotAvailableException)
        {
            Program.Check(e.Message, false);
        }
        finally
        {
            if (!app.HasExited)
                app.Kill();
            app.WaitForExit();
            foreach (var window in new[] { alpha, beta, large, small })
                window.Shut();
        }
    }

    private static void Click(Process app, string text, string output, string? screenshot)
    {
        if (screenshot is null)
        {
            Desktop.MoveTo(new PointI(600, 500));
            Desktop.OpenTrayMenu(app.Id);
        }
        var area = Find(AutomationElement.RootElement, app, Strings.Resources.GetString(text)!).Current.BoundingRectangle;
        if (screenshot is not null)
            Desktop.Screenshot(Path.Combine(output, screenshot));
        Desktop.MoveTo(new PointI((int)(area.Left + area.Width / 2), (int)(area.Top + area.Height / 2)));
        Desktop.Button(Desktop.LeftDown);
        Desktop.Button(Desktop.LeftUp);
        Thread.Sleep(500);
    }

    private static AutomationElement Find(AutomationElement root, Process app, string name)
    {
        var condition = new AndCondition(
            new PropertyCondition(AutomationElement.ProcessIdProperty, app.Id),
            new PropertyCondition(AutomationElement.NameProperty, name));
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromSeconds(15))
        {
            // Look only inside this program, because a search of the whole desktop is slow.
            var windows = root == AutomationElement.RootElement
                ? root.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, app.Id))
                    .Cast<AutomationElement>()
                : [root];
            foreach (var window in windows)
            {
                if (window.FindFirst(TreeScope.Subtree, condition) is { } found)
                    return found;
            }
            Thread.Sleep(300);
        }
        throw new TimeoutException($"'{name}' did not appear.");
    }

    private static void PressLayoutHotkey()
    {
        Desktop.Key(Keys.LControlKey, true);
        Desktop.Key(Keys.LMenu, true);
        Desktop.Key(Keys.Home, true);
        Desktop.Key(Keys.Home, false);
        Desktop.Key(Keys.LMenu, false);
        Desktop.Key(Keys.LControlKey, false);
        Thread.Sleep(3000);
    }

    private static FormWindowState State(TargetWindow window) => window.Invoke(() => window.WindowState);

    private static RectI Bounds(TargetWindow window) => Desktop.VisibleBounds(window.WindowHandle);

    private static void Same(string what, RectI expected, RectI actual) =>
        Program.Check($"{what}: expected {expected}, got {actual}", expected == actual);
}
