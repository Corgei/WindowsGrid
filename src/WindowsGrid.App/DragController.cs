using System.Runtime.InteropServices;
using System.Windows.Threading;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>
/// Watches mouse, keyboard and window drags, and runs the grid gesture.
/// <para>
/// Everything here runs on one thread of its own, so that a busy settings window can never make
/// the mouse stutter. No code is injected into other processes.
/// </para>
/// <para>
/// When grid mode starts, Windows is still in its own move loop for the window. The controller
/// ends that loop by injecting a left-button release, places the window itself from then on, and
/// later swallows the real release. A normal release also lets programs that react to the end of
/// a drag, such as browsers with torn-off tabs, finish properly.
/// </para>
/// </summary>
internal sealed class DragController : IDisposable
{
    private static readonly TimeSpan MoveLoopTimeout = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(80);
    private const int SettlePasses = 3;

    private readonly Thread _thread;
    private readonly Native.HookProc _mouseProc;
    private readonly Native.HookProc _keyProc;
    private readonly Native.WinEventProc _eventProc;
    private Dispatcher _dispatcher = null!;
    private nint _mouseHook, _keyHook, _eventHook;
    private DispatcherTimer _loopTimer = null!;
    private DispatcherTimer _settleTimer = null!;

    private volatile Settings _settings;

    // Inputs whose press was swallowed. Their release must be swallowed too.
    private readonly HashSet<string> _swallowed = [];
    private bool _leftDown;
    private bool _swallowLeftUp;
    private nint _movingWindow;

    private GridSession? _session;
    private nint _window;
    private RectI _originalRect;
    private RectI _normalRect;
    private bool _wasMaximized;
    private bool _releaseInjected;
    private bool _moveLoopEnded;
    private Insets _insets;
    private uint _insetsDpi;

    private nint _settleWindow;
    private GridPlacement? _settlePlacement;
    private int _settlePass;

    public DragController(Settings settings)
    {
        _settings = settings;
        _mouseProc = OnMouse;
        _keyProc = OnKey;
        _eventProc = OnWinEvent;

        using var ready = new ManualResetEventSlim();
        Exception? failure = null;
        _thread = new Thread(() =>
        {
            _dispatcher = Dispatcher.CurrentDispatcher;
            try
            {
                Attach();
            }
            catch (Exception e)
            {
                failure = e;
            }
            ready.Set();
            if (failure is null)
                Dispatcher.Run();
            Detach();
        })
        { Name = "Input", IsBackground = true, Priority = ThreadPriority.Highest };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        ready.Wait();
        if (failure is not null)
            throw new InvalidOperationException("Could not watch the mouse and keyboard.", failure);
    }

    /// <summary>Raised on the input thread when the overlay should show a placement.</summary>
    public event Action<GridPlacement, nint>? PlacementChanged;

    /// <summary>Raised on the input thread before the grid changes a window, with its bounds so far.</summary>
    public event Action<nint, RectI>? Arranging;

    /// <summary>Raised on the input thread when the gesture ends.</summary>
    public event Action? Ended;

    public bool Enabled { get; set; } = true;

    public void Configure(Settings settings) => _settings = settings;

    public void Dispose()
    {
        _dispatcher.InvokeShutdown();
        _thread.Join(TimeSpan.FromSeconds(2));
    }

    private void Attach()
    {
        nint module = Native.GetModuleHandleW(null);
        _mouseHook = Native.SetWindowsHookExW(Native.WH_MOUSE_LL, _mouseProc, module, 0);
        _keyHook = Native.SetWindowsHookExW(Native.WH_KEYBOARD_LL, _keyProc, module, 0);
        if (_mouseHook == 0 || _keyHook == 0)
        {
            int error = Marshal.GetLastPInvokeError();
            Detach();
            throw new System.ComponentModel.Win32Exception(error);
        }
        _eventHook = Native.HookWinEvents(
            Native.EVENT_SYSTEM_MOVESIZESTART, Native.EVENT_SYSTEM_MOVESIZEEND, _eventProc);

        _loopTimer = new DispatcherTimer(DispatcherPriority.Send) { Interval = MoveLoopTimeout };
        _loopTimer.Tick += (_, _) => OnMoveLoopEnded();
        _settleTimer = new DispatcherTimer(DispatcherPriority.Send) { Interval = SettleDelay };
        _settleTimer.Tick += (_, _) => Settle();
    }

    private void Detach()
    {
        if (_mouseHook != 0) Native.UnhookWindowsHookEx(_mouseHook);
        if (_keyHook != 0) Native.UnhookWindowsHookEx(_keyHook);
        if (_eventHook != 0) Native.UnhookWinEvent(_eventHook);
        _mouseHook = _keyHook = _eventHook = 0;
    }

    // An exception must not leave a hook callback: it would end the process in the middle of input.
    private nint OnMouse(int code, nint wParam, nint lParam)
    {
        try
        {
            if (code >= 0 && HandleMouse((int)wParam, Marshal.PtrToStructure<Native.MouseHookData>(lParam)))
                return 1;
        }
        catch (Exception e)
        {
            Log.Write(e);
        }
        return Native.CallNextHookEx(0, code, wParam, lParam);
    }

    private nint OnKey(int code, nint wParam, nint lParam)
    {
        try
        {
            if (code >= 0)
            {
                var data = Marshal.PtrToStructure<Native.KeyHookData>(lParam);
                bool down = (int)wParam is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN;
                if (HandleInput($"Key:{data.VirtualKey}", down))
                    return 1;
            }
        }
        catch (Exception e)
        {
            Log.Write(e);
        }
        return Native.CallNextHookEx(0, code, wParam, lParam);
    }

    /// <returns>True to hide the event from other programs.</returns>
    private bool HandleMouse(int message, Native.MouseHookData data)
    {
        if (data.ExtraInfo == Native.InjectedMarker)
            return false;
        var cursor = new PointI(data.Point.X, data.Point.Y);
        switch (message)
        {
            case Native.WM_MOUSEMOVE:
                if (_session?.MoveCursor(cursor) == true)
                    Apply();
                return false;

            case Native.WM_LBUTTONDOWN:
                // A session that is still open here lost its release, for example to a locked screen.
                End();
                _swallowLeftUp = false;
                _leftDown = true;
                return false;

            case Native.WM_LBUTTONUP:
                _leftDown = false;
                if (_session is not null)
                {
                    _session.MoveCursor(cursor);
                    // If the injected release has not gone out yet, the real one does its job.
                    _swallowLeftUp = _releaseInjected;
                    Finish();
                }
                bool swallow = _swallowLeftUp;
                _swallowLeftUp = false;
                return swallow;

            case Native.WM_RBUTTONDOWN: return HandleInput(Settings.MouseRight, true);
            case Native.WM_RBUTTONUP: return HandleInput(Settings.MouseRight, false);
            case Native.WM_MBUTTONDOWN: return HandleInput(Settings.MouseMiddle, true);
            case Native.WM_MBUTTONUP: return HandleInput(Settings.MouseMiddle, false);
            case Native.WM_XBUTTONDOWN: return HandleInput($"Mouse:X{data.MouseData >> 16}", true);
            case Native.WM_XBUTTONUP: return HandleInput($"Mouse:X{data.MouseData >> 16}", false);
            default: return false;
        }
    }

    private bool HandleInput(string input, bool down)
    {
        var settings = _settings;
        if (!down)
        {
            if (!_swallowed.Remove(input))
                return false;
            if (_session is not null && settings.ResizeInputs.Contains(input)
                && !settings.ResizeInputs.Any(_swallowed.Contains))
            {
                _session.EndSelectStart();
                Apply();
            }
            return true;
        }

        // Auto-repeat of a key that is already in use.
        if (_swallowed.Contains(input))
            return true;

        bool resize = settings.ResizeInputs.Contains(input);
        bool move = settings.MoveInputs.Contains(input);
        if (_session is null)
        {
            if (!Enabled || !_leftDown || !(resize || move) || !TryStart(resize ? GridPhase.SelectStart : GridPhase.Move))
                return false;
        }
        else if (resize)
        {
            _session.BeginSelectStart();
            Apply();
        }
        else if (move)
        {
            if (Native.TryGetOuterRect(_window, out var outer))
                _session.BeginMove(outer.Expand(Negate(CurrentInsets())));
            Apply();
        }
        else if (input == $"Key:{Native.VK_ESCAPE}")
        {
            Cancel();
        }
        else
        {
            return false;
        }
        _swallowed.Add(input);
        return true;
    }

    private bool TryStart(GridPhase phase)
    {
        nint window = Native.GetWindowInMoveLoop();
        if (window == 0)
            window = _movingWindow;
        if (window == 0 || !Native.IsWindow(window) || Native.IsSizingCursor()
            || !Native.TryGetOuterRect(window, out var outer))
            return false;

        StopSettling();
        _window = window;
        _releaseInjected = false;
        _moveLoopEnded = false;
        _insetsDpi = 0;
        var visible = outer.Expand(Negate(CurrentInsets()));
        _session = new GridSession(LayoutAt, visible, CursorPosition(), phase);
        if (window == _movingWindow)
            Arranging?.Invoke(window, _normalRect);
        // The hook must return before input is injected.
        _dispatcher.BeginInvoke(DispatcherPriority.Send, InjectRelease);
        Apply();
        return true;
    }

    private static PointI CursorPosition()
    {
        var position = System.Windows.Forms.Cursor.Position;
        return new PointI(position.X, position.Y);
    }

    private GridLayout LayoutAt(PointI point)
    {
        var settings = _settings;
        return GridLayout.ForMonitor(
            Native.GetWorkArea(point), settings.Columns, settings.Rows, settings.TransposeOnPortrait);
    }

    private void InjectRelease()
    {
        if (_session is null || _releaseInjected || !_leftDown)
            return;
        _releaseInjected = true;
        _loopTimer.Start();
        Native.InjectLeftUp();
    }

    private void OnWinEvent(nint hook, uint type, nint hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (type == Native.EVENT_SYSTEM_MOVESIZESTART)
        {
            _movingWindow = hwnd;
            if (_session is null && Native.TryGetOuterRect(hwnd, out var rect))
            {
                _originalRect = rect;
                _wasMaximized = Native.IsZoomed(hwnd);
                _normalRect = Native.TryGetNormalRect(hwnd, out var normal) ? normal : rect;
            }
        }
        else if (type == Native.EVENT_SYSTEM_MOVESIZEEND)
        {
            _movingWindow = 0;
            if (hwnd == _window)
                OnMoveLoopEnded();
        }
    }

    private void OnMoveLoopEnded()
    {
        _loopTimer.Stop();
        if (_session is null || _moveLoopEnded)
            return;
        _moveLoopEnded = true;
        Apply();
    }

    private void Apply()
    {
        if (_session is null)
            return;
        PlacementChanged?.Invoke(_session.Placement, _window);
        // Until the move loop ends, Windows would drag the window straight back to the cursor.
        if (_moveLoopEnded)
            Place(_window, _session.Placement);
    }

    private void Place(nint window, GridPlacement placement)
    {
        // Letting go at a screen edge can make Windows snap or maximize the window.
        if (Native.IsZoomed(window))
            Native.Restore(window);

        var target = placement.Bounds.Expand(CurrentInsets());
        uint flags = Native.SWP_NOZORDER | Native.SWP_NOOWNERZORDER | Native.SWP_NOACTIVATE | Native.SWP_ASYNCWINDOWPOS;
        if (!placement.Resizes || !Native.IsResizable(window))
            flags |= Native.SWP_NOSIZE;
        Native.SetWindowPos(window, 0, target.Left, target.Top, target.Width, target.Height, flags);
    }

    private Insets CurrentInsets()
    {
        // Measuring during a resize can catch the window between two states, so measure once
        // and again only when the window reaches a monitor with another scale.
        uint dpi = Native.GetDpiForWindow(_window);
        if (dpi != _insetsDpi)
        {
            _insets = Native.GetInvisibleBorders(_window);
            _insetsDpi = dpi;
        }
        return _insets;
    }

    private void Finish()
    {
        var placement = _session!.Placement;
        Apply();
        End();
        // Programs can answer late, and a change of monitor can rescale the window. Check the
        // result for a moment and correct it.
        _settleWindow = _window;
        _settlePlacement = placement;
        _settlePass = 0;
        _settleTimer.Start();
    }

    private void Settle()
    {
        if (_settlePlacement is not { } placement || _leftDown || _session is not null
            || !Native.TryGetOuterRect(_settleWindow, out var outer))
        {
            StopSettling();
            return;
        }

        _insetsDpi = 0;
        var target = placement.Bounds.Expand(CurrentInsets());
        bool settled = placement.Resizes && Native.IsResizable(_settleWindow)
            ? outer == target
            : outer.TopLeft == target.TopLeft;
        if (Native.IsZoomed(_settleWindow) || !settled)
            Place(_settleWindow, placement);
        if (++_settlePass >= SettlePasses)
            StopSettling();
    }

    private void StopSettling()
    {
        _settleTimer.Stop();
        _settlePlacement = null;
    }

    private void Cancel()
    {
        nint window = _window;
        _swallowLeftUp = _releaseInjected;
        End();
        if (_wasMaximized)
            return;
        var r = _originalRect;
        Native.SetWindowPos(window, 0, r.Left, r.Top, r.Width, r.Height,
            Native.SWP_NOZORDER | Native.SWP_NOOWNERZORDER | Native.SWP_NOACTIVATE | Native.SWP_ASYNCWINDOWPOS);
    }

    private void End()
    {
        _loopTimer.Stop();
        if (_session is null)
            return;
        _session = null;
        Ended?.Invoke();
    }

    private static Insets Negate(Insets i) => new(-i.Left, -i.Top, -i.Right, -i.Bottom);
}
