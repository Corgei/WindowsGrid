using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using WindowsGrid.Core;

namespace WindowsGrid.App;

public partial class App : Application
{
    public const string Owner = "Corgei";
    public const string Repository = "WindowsGrid";
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromHours(24);

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private Mutex? _singleInstance;
    private Settings _settings = new();
    private DragController? _controller;
    private OverlayWindow? _overlay;
    private TrayIcon? _tray;
    private SettingsWindow? _settingsWindow;
    private DispatcherTimer? _updateTimer;
    private Version? _announced;
    private WindowSizes? _sizes;
    private WindowLayouts? _layouts;
    private LayoutStore? _layoutStore;
    private SaveLayoutWindow? _saveLayoutWindow;
    private HotkeyListener? _hotkey, _layoutHotkey;
    private UpdateWindow? _updateWindow;
    private Uri? _updateSource;
    private string[] _passOn = [];

    // The newest overlay state, handed from the input thread to this one.
    private (GridPlacement Placement, nint Window)? _latest;
    private readonly Lock _latestGate = new();
    private int _overlayPending;

    public static Version CurrentVersion => typeof(App).Assembly.GetName().Version!;

    public static string CurrentVersionName => UpdateChecker.DisplayName(CurrentVersion);

    public static Uri RepositoryPage { get; } = new($"https://github.com/{Owner}/{Repository}");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Write(args.Exception);
            MessageBox.Show(args.Exception.Message, "WindowsGrid", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Log.Write(args.ExceptionObject);

        // Arguments: --no-splash, --settings, --save-layout, --check-updates, --uninstall, --config <file>
        // For the end-to-end test: --update-source <address on this computer>
        // Between two versions during an update: --apply-update <program> --wait-for <process>,
        // --signal <event>, --updated, --update-failed
        if (Argument(e.Args, "--config") is { } config)
        {
            AppPaths.SettingsFile = Path.GetFullPath(config);
            _passOn = ["--config", AppPaths.SettingsFile];
        }
        if (Argument(e.Args, "--apply-update") is { } target)
        {
            Updater.Apply(target, int.Parse(Argument(e.Args, "--wait-for")!), Argument(e.Args, "--signal")!, _passOn);
            Shutdown();
            return;
        }
        // Only this computer may stand in for GitHub.
        if (Uri.TryCreate(Argument(e.Args, "--update-source"), UriKind.Absolute, out var source) && source.IsLoopback)
            _updateSource = source;

        // Every message below needs the language, so read the settings first.
        _settings = LoadSettings(out var settingsError);
        Strings.Use(_settings.Language);
        if (e.Args.Contains("--uninstall"))
        {
            Uninstall();
            return;
        }

        _singleInstance = new Mutex(false, @"Local\WindowsGrid.SingleInstance");
        if (!AcquireSingleInstance())
        {
            MessageBox.Show(Strings.App_AlreadyRunning, "WindowsGrid");
            Shutdown();
            return;
        }

        _overlay = new OverlayWindow(_settings);
        try
        {
            _controller = new DragController(_settings);
        }
        catch (InvalidOperationException error)
        {
            Log.Write(error);
            MessageBox.Show($"{Strings.App_InputFailed}\n{error.InnerException?.Message}", "WindowsGrid",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }
        _controller.PlacementChanged += (placement, window) => PostOverlay((placement, window));
        _controller.Ended += () => PostOverlay(null);
        _sizes = new WindowSizes(AppPaths.SizesFile);
        _controller.Arranging += (window, bounds) =>
            Dispatcher.BeginInvoke(() => _sizes.RememberBeforeGrid(window, bounds));
        _hotkey = new HotkeyListener();
        _hotkey.Pressed += () => ResetWindow(Native.GetForegroundWindow());
        _layouts = new WindowLayouts(_sizes);
        _layoutStore = WindowLayouts.LoadStore();
        _layoutHotkey = new HotkeyListener();
        _layoutHotkey.Pressed += () => RestoreLayout(_layoutStore.Default);
        _tray = new TrayIcon(this);
        ResumeHotkeys();
        Log.Write($"Started {CurrentVersionName}");

        // An update waits for this sign, so nothing before it may wait for the user.
        if (Argument(e.Args, "--signal") is { } signal)
            Updater.SignalStarted(signal);
        FinishUpdate(e.Args);

        if (settingsError is not null)
        {
            Log.Write(settingsError);
            MessageBox.Show($"{Strings.App_SettingsUnreadable}\n\n{AppPaths.SettingsFile}\n{settingsError.Message}",
                "WindowsGrid", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        if (_settings.ShowSplash && !e.Args.Contains("--no-splash"))
            new SplashWindow().Show();
        if (e.Args.Contains("--settings"))
            ShowSettings();
        if (e.Args.Contains("--save-layout"))
            ShowSaveLayout();
        if (e.Args.Contains("--check-updates"))
            _tray.CheckForUpdates();

        _updateTimer = new DispatcherTimer { Interval = UpdateInterval };
        _updateTimer.Tick += (_, _) => AutomaticUpdateCheck();
        _updateTimer.Start();
        AutomaticUpdateCheck();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _sizes?.Dispose();
        _hotkey?.Dispose();
        _layoutHotkey?.Dispose();
        _tray?.Dispose();
        _http.Dispose();
        base.OnExit(e);
    }

    public bool GridEnabled
    {
        get => _controller!.Enabled;
        set => _controller!.Enabled = value;
    }

    public void ShowSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(_settings.Clone());
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
            _settingsWindow.Show();
        }
        _settingsWindow.Activate();
    }

    public void ShowAbout() => MessageBox.Show(
        $"WindowsGrid {CurrentVersionName}\n\n{Strings.About_Description}\n{RepositoryPage}",
        Strings.About_Title);

    /// <summary>Saves new settings and puts them to use at once.</summary>
    public void ApplySettings(Settings settings)
    {
        settings.Normalize();
        settings.Save(AppPaths.SettingsFile);
        _settings = settings.Clone();
        _controller!.Configure(_settings);
        _overlay!.Configure(_settings);
        Strings.Use(_settings.Language);
        _tray!.ShowTexts();
        ResumeHotkeys();
    }

    /// <summary>The name of the reset hotkey, or null when there is none.</summary>
    public string? ResetHotkeyName =>
        Hotkey.TryParse(_settings.ResetHotkey, out var hotkey) ? HotkeyListener.DisplayName(hotkey) : null;

    /// <summary>The name of the hotkey for layouts, or null when there is none.</summary>
    public string? LayoutHotkeyName =>
        Hotkey.TryParse(_settings.LayoutHotkey, out var hotkey) ? HotkeyListener.DisplayName(hotkey) : null;

    public void PauseHotkeys()
    {
        _hotkey!.Stop();
        _layoutHotkey!.Stop();
    }

    public void ResumeHotkeys()
    {
        PauseHotkeys();
        if (Hotkey.TryParse(_settings.ResetHotkey, out var hotkey) && !_hotkey!.Listen(hotkey))
            _tray!.Notify(Strings.Reset_Title, string.Format(Strings.Reset_HotkeyTaken, ResetHotkeyName), ShowSettings);
        // Without a layout the key stays free for other programs.
        if (_layoutStore!.Default is not null && Hotkey.TryParse(_settings.LayoutHotkey, out hotkey)
            && !_layoutHotkey!.Listen(hotkey))
            _tray!.Notify(Strings.Layout_Title, string.Format(Strings.Reset_HotkeyTaken, LayoutHotkeyName), ShowSettings);
    }

    public LayoutStore Layouts => _layoutStore!;

    public bool CanUndoLayout => _layouts!.CanUndo;

    public async void UndoLayout() => await _layouts!.UndoAsync();

    /// <summary>Brings the open windows back to their places, and says what was not possible.</summary>
    public async void RestoreLayout(WindowLayout? layout)
    {
        if (layout is null || await _layouts!.RestoreAsync(layout) is not { } result)
            return;
        var lines = new List<string>
        {
            result.Placed > 0
                ? string.Format(Strings.Layout_Done, result.Placed, result.Total)
                : string.Format(Strings.Layout_NothingMoved, result.Total),
        };
        if (result.Missing.Count > 0)
            lines.Add(string.Format(Strings.Layout_Missing, Shorten(result.Missing)));
        if (result.Failed.Count > 0)
            lines.Add(string.Format(Strings.Layout_Failed, Shorten(result.Failed)));
        if (result.WithoutMonitor > 0)
            lines.Add(string.Format(Strings.Layout_NoMonitor, result.WithoutMonitor));
        _tray!.Notify(layout.Name, string.Join("\n", lines), result.Placed > 0 ? UndoLayout : null);

        // Windows cuts long notices off.
        static string Shorten(IReadOnlyList<string> names)
        {
            const int most = 3, longest = 24;
            string text = string.Join(", ", names.Take(most).Select(n => n.Length > longest ? n[..longest] + "..." : n));
            return names.Count > most ? $"{text} +{names.Count - most}" : text;
        }
    }

    public void ShowSaveLayout()
    {
        if (_saveLayoutWindow is null)
        {
            _saveLayoutWindow = new SaveLayoutWindow(this, _layoutStore!.FreeName(Strings.Layout_DefaultName));
            _saveLayoutWindow.Closed += (_, _) => _saveLayoutWindow = null;
            _saveLayoutWindow.Show();
        }
        _saveLayoutWindow.Activate();
    }

    /// <summary>Saves the places that the chosen windows have now.</summary>
    /// <returns>False when the user has to change something first.</returns>
    public bool SaveLayout(Window owner, string name, HashSet<nint> chosen)
    {
        if (_layoutStore!.Find(name) is { } old && MessageBox.Show(owner, string.Format(Strings.Layout_Replace, old.Name),
            Strings.Layout_SaveTitle, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return false;
        var windows = WindowLayouts.Capture(out var monitors).Where(w => chosen.Contains(w.Handle)).Select(w => w.Window);
        if (!ChangeLayouts(store => store.Set(new WindowLayout(name, monitors, [.. windows]))))
            return false;
        bool usesHotkey = LayoutHotkeyName is not null && _layoutStore.Default == _layoutStore.Find(name);
        _tray!.Notify(Strings.Layout_Title, usesHotkey
            ? string.Format(Strings.Layout_Saved, name, LayoutHotkeyName)
            : string.Format(Strings.Layout_SavedMenu, name));
        return true;
    }

    public void DeleteLayout(string name)
    {
        if (MessageBox.Show(string.Format(Strings.Layout_Delete, name), Strings.Layout_Title,
            MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            ChangeLayouts(store => store.Remove(name));
    }

    public void ChooseLayout(string name) => ChangeLayouts(store => store.SetDefault(name));

    private bool ChangeLayouts(Action<LayoutStore> change)
    {
        try
        {
            change(_layoutStore!);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write(e);
            MessageBox.Show($"{Strings.Layout_WriteFailed}\n{e.Message}", "WindowsGrid",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
        ResumeHotkeys();
        return true;
    }

    /// <summary>Brings a window back to its original size, and explains when that is not possible.</summary>
    public async void ResetWindow(nint window)
    {
        string title = Native.GetTitle(window);
        string? message = await _sizes!.ResetAsync(window) switch
        {
            ResetOutcome.Approximate => Strings.Reset_Approximate,
            ResetOutcome.Unknown => Strings.Reset_Unknown,
            ResetOutcome.Denied => Strings.Reset_Denied,
            ResetOutcome.NotAWindow => Strings.Reset_NotAWindow,
            _ => null,
        };
        if (message is not null)
            _tray!.Notify(Strings.Reset_Title, string.Format(message, title));
    }

    /// <summary>Makes the current size of a window its original one.</summary>
    public void SetOriginalSize(nint window) => _tray!.Notify(Strings.Reset_Title,
        _sizes!.SetOriginal(window)
            ? string.Format(Strings.Reset_Set, Native.GetTitle(window))
            : Strings.Reset_NotAWindow);

    /// <summary>Hands over to an installed copy.</summary>
    public void RestartAs(string executable)
    {
        // Release the lock first, because the new copy looks for it as it starts.
        _singleInstance?.ReleaseMutex();
        Process.Start(new ProcessStartInfo(executable, "--no-splash") { UseShellExecute = true });
        Shutdown();
    }

    public static void Open(Uri page) => Process.Start(new ProcessStartInfo(page.AbsoluteUri) { UseShellExecute = true });

    public Task<UpdateResult> CheckForUpdatesAsync() =>
        new UpdateChecker(_http, Owner, Repository, _updateSource).CheckAsync(CurrentVersion);

    /// <summary>Asks whether to install a new version.</summary>
    public void ShowUpdate(UpdateResult update)
    {
        if (_updateWindow is null)
        {
            _updateWindow = new UpdateWindow(this, update);
            _updateWindow.Closed += (_, _) => _updateWindow = null;
            _updateWindow.Show();
        }
        _updateWindow.Activate();
    }

    /// <summary>Downloads a new version and hands over to it.</summary>
    public async Task UpdateAsync(UpdateResult update, IProgress<double> progress, CancellationToken cancel)
    {
        await Updater.PrepareAsync(_http, update, _passOn, progress, cancel);
        Log.Write($"Updating to {UpdateChecker.DisplayName(update.Latest!)}");
        Shutdown();
    }

    private void FinishUpdate(string[] arguments)
    {
        bool updated = arguments.Contains("--updated");
        if (updated)
        {
            Installer.RefreshVersion();
            _tray!.Notify(Strings.Update_Title, string.Format(Strings.Update_Done, CurrentVersionName));
        }
        else if (arguments.Contains("--update-failed"))
        {
            _tray!.Notify(Strings.Update_Title, string.Format(Strings.Update_RolledBack, CurrentVersionName));
        }
        _ = Updater.CleanUpAsync(keepPrevious: updated);
    }

    private static string? Argument(string[] arguments, string name)
    {
        int index = Array.IndexOf(arguments, name);
        return index >= 0 && index + 1 < arguments.Length ? arguments[index + 1] : null;
    }

    private async void AutomaticUpdateCheck()
    {
        if (!_settings.CheckForUpdates)
            return;
        var result = await CheckForUpdatesAsync();
        if (result.Status == UpdateStatus.Failed)
            Log.Write($"Update check failed: {result.Error}");
        // Say it once per version and run, not every day.
        if (result.Status == UpdateStatus.UpdateAvailable && result.Latest != _announced)
        {
            _announced = result.Latest;
            _tray?.AnnounceUpdate(result);
        }
    }

    private bool AcquireSingleInstance()
    {
        try
        {
            // Leave time for a copy that is just handing over.
            return _singleInstance!.WaitOne(TimeSpan.FromSeconds(1));
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    private static Settings LoadSettings(out Exception? error)
    {
        error = null;
        try
        {
            return Settings.Load(AppPaths.SettingsFile);
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            error = e;
            return new Settings();
        }
    }

    private void Uninstall()
    {
        var answer = MessageBox.Show(Strings.Uninstall_Question,
            "WindowsGrid", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer == MessageBoxResult.Yes)
        {
            using var running = new Mutex(false, @"Local\WindowsGrid.SingleInstance", out bool created);
            if (!created)
            {
                MessageBox.Show(Strings.Uninstall_CloseFirst, "WindowsGrid");
            }
            else
            {
                Installer.Uninstall();
                MessageBox.Show(Strings.Uninstall_Done, "WindowsGrid");
            }
        }
        Shutdown();
    }

    private void PostOverlay((GridPlacement, nint)? state)
    {
        lock (_latestGate)
            _latest = state;
        // Skip states that are already out of date when the drawing thread gets to them.
        if (Interlocked.Exchange(ref _overlayPending, 1) == 0)
            Dispatcher.BeginInvoke(DispatcherPriority.Send, UpdateOverlay);
    }

    private void UpdateOverlay()
    {
        Interlocked.Exchange(ref _overlayPending, 0);
        (GridPlacement Placement, nint Window)? state;
        lock (_latestGate)
            state = _latest;
        if (state is { } s)
            _overlay!.ShowPlacement(s.Placement, s.Window);
        else
            _overlay!.Hide();
    }
}
