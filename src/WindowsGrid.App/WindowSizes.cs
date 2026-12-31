using System.IO;
using System.Runtime.InteropServices;
using WindowsGrid.Core;

namespace WindowsGrid.App;

internal enum ResetOutcome
{
    Done,

    /// <summary>The window went back to its bounds before it was arranged. The original is not known.</summary>
    Approximate,
    Unknown,
    Denied,
    NotAWindow,
}

/// <summary>
/// Notes the bounds that programs choose for their windows, and brings windows back to them.
/// Runs on the thread of the user interface.
/// </summary>
internal sealed class WindowSizes : IDisposable
{
    // Many programs still arrange their window just after they show it.
    private static readonly TimeSpan OpeningTime = TimeSpan.FromMilliseconds(600);
    private const int OpeningChecks = 10;
    private static readonly TimeSpan PassDelay = TimeSpan.FromMilliseconds(100);
    private const int Passes = 6;

    private readonly OriginalSizes _store;
    private readonly Native.WinEventProc _eventProc;
    private readonly nint _showHook, _moveHook;
    private readonly HashSet<nint> _opening = [];
    private readonly Dictionary<nint, WindowBounds> _beforeGrid = [];

    // Windows that are not new. A program can hide a window and show it again much later.
    private HashSet<nint> _seen;
    private int _seenLimit = 1000;

    public WindowSizes(string path)
    {
        _store = OriginalSizes.Load(path, out var error);
        if (error is not null)
            Log.Write(error);
        _eventProc = OnWinEvent;
        _showHook = Native.HookOtherWindows(Native.EVENT_OBJECT_SHOW, Native.EVENT_OBJECT_SHOW, _eventProc);
        _moveHook = Native.HookOtherWindows(
            Native.EVENT_SYSTEM_MOVESIZESTART, Native.EVENT_SYSTEM_MOVESIZESTART, _eventProc);
        _seen = [.. Native.GetTopLevelWindows()];
    }

    public void Dispose()
    {
        Native.UnhookWinEvent(_showHook);
        Native.UnhookWinEvent(_moveHook);
    }

    /// <summary>The windows that can be reset, from front to back.</summary>
    public static List<(nint Window, string Title)> GetWindows() =>
        [.. Native.GetTopLevelWindows().Where(Native.IsProgramWindow).Select(w => (w, Native.GetTitle(w)))];

    /// <summary>Keeps the bounds of a window from before WindowsGrid first arranged it.</summary>
    public void RememberBeforeGrid(nint window, RectI bounds)
    {
        foreach (nint closed in _beforeGrid.Keys.Where(w => !Native.IsWindow(w)).ToList())
            _beforeGrid.Remove(closed);
        _beforeGrid.TryAdd(window, WindowBounds.From(bounds, DpiOf(window)));
    }

    /// <summary>Makes the current bounds of a window its original ones.</summary>
    public bool SetOriginal(nint window)
    {
        if (KeyOf(window) is not { } key || !Native.TryGetNormalRect(window, out var rect))
            return false;
        _store.Set(key, WindowBounds.From(rect, DpiOf(window)));
        return true;
    }

    public async Task<ResetOutcome> ResetAsync(nint window)
    {
        if (!Native.IsProgramWindow(window))
            return ResetOutcome.NotAWindow;

        var bounds = KeyOf(window) is { } key ? _store.Find(key) : null;
        bool known = bounds is not null;
        bounds ??= _beforeGrid.GetValueOrDefault(window);
        if (bounds is null && (Native.IsZoomed(window) || Native.IsArranged(window))
            && Native.TryGetNormalRect(window, out var normal))
            bounds = WindowBounds.From(normal, DpiOf(window));
        if (bounds is null)
            return ResetOutcome.Unknown;

        var middle = new PointI(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        var target = bounds.FitInto(Native.GetWorkArea(middle), Native.GetDpiAt(middle));
        if (!await MoveAsync(window, target))
            return ResetOutcome.Denied;
        return known ? ResetOutcome.Done : ResetOutcome.Approximate;
    }

    /// <returns>False when Windows does not allow it.</returns>
    private static async Task<bool> MoveAsync(nint window, RectI target)
    {
        // Programs answer late, and a change of monitor can rescale the window, so check a few times.
        for (int pass = 0; pass < Passes; pass++)
        {
            // Never pull a window out of the user's hand.
            if (!Native.IsWindow(window) || Native.GetWindowInMoveLoop() == window)
                return true;
            if (Native.IsZoomed(window) || Native.IsIconic(window))
                Native.Restore(window);
            if ((!Native.TryGetOuterRect(window, out var current) || current != target || Native.IsArranged(window))
                && !Native.SetWindowPos(window, 0, target.Left, target.Top, target.Width, target.Height,
                    Native.SWP_NOZORDER | Native.SWP_NOOWNERZORDER | Native.SWP_NOACTIVATE | Native.SWP_ASYNCWINDOWPOS)
                && Marshal.GetLastPInvokeError() == Native.ERROR_ACCESS_DENIED)
                return false;
            await Task.Delay(PassDelay);
        }
        return true;
    }

    private void OnWinEvent(nint hook, uint type, nint hwnd, int idObject, int idChild, uint thread, uint time)
    {
        // An exception must not reach Windows from here.
        try
        {
            if (type == Native.EVENT_SYSTEM_MOVESIZESTART)
            {
                // The user is faster than the timer. What the window has now is still its own choice.
                if (_opening.Remove(hwnd))
                    Record(hwnd);
            }
            else if (hwnd != 0 && idObject == 0 && idChild == 0 && Native.IsTopLevel(hwnd) && _seen.Add(hwnd))
            {
                if (_seen.Count > _seenLimit)
                {
                    _seen = [.. _seen.Where(Native.IsWindow)];
                    _seenLimit = Math.Max(1000, _seen.Count * 2);
                }
                _opening.Add(hwnd);
                RecordWhenOpen(hwnd);
            }
        }
        catch (Exception e)
        {
            Log.Write(e);
        }
    }

    private async void RecordWhenOpen(nint window)
    {
        try
        {
            // Store apps stay cloaked until they have started.
            for (int check = 0; check < OpeningChecks; check++)
            {
                await Task.Delay(OpeningTime);
                if (!_opening.Contains(window))
                    return;
                if (!Native.IsCloaked(window))
                    break;
            }
            if (_opening.Remove(window))
                Record(window);
        }
        catch (Exception e)
        {
            Log.Write(e);
        }
    }

    private void Record(nint window)
    {
        if (!Native.IsProgramWindow(window) || KeyOf(window) is not { } key
            || !Native.TryGetNormalRect(window, out var rect))
            return;
        try
        {
            _store.RecordFirst(key, WindowBounds.From(rect, DpiOf(window)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The size is still known until WindowsGrid closes.
            Log.Write(e);
        }
    }

    private static string? KeyOf(nint window) =>
        Native.GetProgram(window) is { } program ? OriginalSizes.KeyFor(program, Native.GetClass(window)) : null;

    private static int DpiOf(nint window) => Native.GetDpiForWindow(window) is > 0 and var dpi ? (int)dpi : 96;
}
