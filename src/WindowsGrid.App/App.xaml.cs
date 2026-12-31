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

        // Arguments: --no-splash, --settings, --uninstall, --config <file>
        int config = Array.IndexOf(e.Args, "--config");
        if (config >= 0 && config + 1 < e.Args.Length)
            AppPaths.SettingsFile = Path.GetFullPath(e.Args[config + 1]);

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

        if (settingsError is not null)
        {
            Log.Write(settingsError);
            MessageBox.Show($"{Strings.App_SettingsUnreadable}\n\n{AppPaths.SettingsFile}\n{settingsError.Message}",
                "WindowsGrid", MessageBoxButton.OK, MessageBoxImage.Warning);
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
        _tray = new TrayIcon(this);
        Log.Write($"Started {CurrentVersionName}");

        if (_settings.ShowSplash && !e.Args.Contains("--no-splash"))
            new SplashWindow().Show();
        if (e.Args.Contains("--settings"))
            ShowSettings();

        _updateTimer = new DispatcherTimer { Interval = UpdateInterval };
        _updateTimer.Tick += (_, _) => AutomaticUpdateCheck();
        _updateTimer.Start();
        AutomaticUpdateCheck();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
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
    }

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
        new UpdateChecker(_http, Owner, Repository).CheckAsync(CurrentVersion);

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
