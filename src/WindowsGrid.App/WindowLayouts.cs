using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>A window that is open now, as a layout would keep it.</summary>
internal sealed record CapturedWindow(nint Handle, string Title, LayoutWindow Window);

/// <param name="Placed">The number of windows that are in their place now.</param>
/// <param name="Failed">The titles of windows that did not move, for example because they run as administrator.</param>
/// <param name="WithoutMonitor">The number of windows whose monitor is not connected.</param>
/// <param name="Missing">The names of programs whose windows are not open.</param>
internal sealed record LayoutResult(
    int Placed, int Total, IReadOnlyList<string> Failed, int WithoutMonitor, IReadOnlyList<string> Missing);

/// <summary>
/// Notes where the windows of all programs are, and brings them back there.
/// Runs on the thread of the user interface.
/// </summary>
internal sealed class WindowLayouts(WindowSizes sizes)
{
    private static readonly TimeSpan PassDelay = TimeSpan.FromMilliseconds(100);
    private const int Passes = 25;
    // Programs can still answer a move that looked finished.
    private const int SettledPasses = 3;

    private WindowLayout? _before;
    private bool _busy;

    public bool CanUndo => _before is not null;

    public static LayoutStore LoadStore()
    {
        var store = LayoutStore.Load(AppPaths.LayoutsFile, Protect, Unprotect, out var error);
        if (error is not null)
            Log.Write(error);
        return store;
    }

    /// <summary>The windows on the current virtual desktop, from front to back.</summary>
    public static List<CapturedWindow> Capture(out List<LayoutMonitor> monitors)
    {
        var connected = Native.GetMonitors();
        var windows = new List<CapturedWindow>();
        foreach (nint window in Native.GetTopLevelWindows().Where(Native.IsProgramWindow))
        {
            int monitor = connected.FindIndex(m => m.Handle == Native.GetMonitor(window));
            var state = StateOf(window);
            RectI rect;
            if (monitor < 0 || Describe(window) is not { } known
                || !(state == LayoutState.Normal ? TryGetVisibleRect(window, out rect) : Native.TryGetNormalRect(window, out rect))
                || rect is not { Width: > 0, Height: > 0 })
                continue;
            windows.Add(new CapturedWindow(window, known.Title, new LayoutWindow(
                known.Kind, known.AppId, known.Instance, known.Title, NameOf(window), monitor,
                RelativeBounds.From(rect, connected[monitor].Monitor.Area), state)));
        }
        monitors = [.. connected.Select(m => m.Monitor)];
        return windows;
    }

    /// <summary>Moves the open windows to their places in a layout.</summary>
    /// <returns>Null when windows are already on the move.</returns>
    public async Task<LayoutResult?> RestoreAsync(WindowLayout layout)
    {
        if (_busy)
            return null;
        var windows = Capture(out var monitors);
        var before = new WindowLayout("", monitors, [.. windows.Select(w => w.Window)]);
        var result = await ApplyAsync(layout, sameWindowsOnly: false);
        if (result.Placed > 0)
            _before = before;
        return result;
    }

    /// <summary>Returns the windows to where they were before the last layout.</summary>
    public async Task UndoAsync()
    {
        if (_busy || _before is not { } before)
            return;
        _before = null;
        await ApplyAsync(before, sameWindowsOnly: true);
    }

    private async Task<LayoutResult> ApplyAsync(WindowLayout layout, bool sameWindowsOnly)
    {
        _busy = true;
        try
        {
            nint active = Native.GetForegroundWindow();
            var open = Native.GetTopLevelWindows().Where(Native.IsProgramWindow)
                .Select(w => (Handle: w, Known: Describe(w))).Where(w => w.Known is not null).ToList();
            var plan = layout.Plan(
                [.. Native.GetMonitors().Select(m => m.Monitor)], [.. open.Select(w => w.Known!)], sameWindowsOnly);

            // All at the same time, so that one slow program does not hold up the others.
            bool[] placed = await Task.WhenAll(plan.Moves.Select(move => PlaceAsync(open[move.Window].Handle, move)));

            // Maximizing a window activates it.
            if (active != 0 && Native.GetForegroundWindow() != active && Native.IsWindow(active) && !Native.IsIconic(active))
                Native.SetForegroundWindow(active);
            return new LayoutResult(
                placed.Count(p => p), layout.Windows.Count,
                [.. plan.Moves.Where((_, i) => !placed[i]).Select(m => open[m.Window].Known!.Title)],
                plan.WithoutMonitor, [.. plan.Missing.Select(w => w.Name).Distinct()]);
        }
        finally
        {
            _busy = false;
        }
    }

    /// <returns>False when the window did not follow.</returns>
    private async Task<bool> PlaceAsync(nint window, LayoutMove move)
    {
        // A minimized window looks right wherever it returns to, so it always has to be moved once.
        if (IsInPlace(window, move) && move.State != LayoutState.Minimized)
            return true;
        if (Native.TryGetNormalRect(window, out var normal))
            sizes.RememberBeforeGrid(window, normal);
        Native.TryGetOuterRect(window, out var start);

        bool moved = false;
        int settled = 0;
        for (int pass = 0; pass < Passes; pass++)
        {
            // Never pull a window out of the user's hand.
            if (!Native.IsWindow(window) || Native.GetWindowInMoveLoop() == window)
                return true;
            if (IsInPlace(window, move) && (moved || move.State != LayoutState.Minimized))
            {
                if (++settled == SettledPasses)
                    return true;
            }
            else
            {
                settled = 0;
                if (!Step(window, move, ref moved))
                    return false;
            }
            await Task.Delay(PassDelay);
        }
        // Some programs do not allow every size. Then the nearest one has to do.
        return move.State == LayoutState.Normal && Native.TryGetOuterRect(window, out var end) && end != start;
    }

    /// <summary>Asks the window to come closer to its place, without waiting for it.</summary>
    /// <returns>False when Windows does not allow it.</returns>
    private static bool Step(nint window, LayoutMove move, ref bool moved)
    {
        if (move.State == LayoutState.Minimized)
        {
            moved = true;
            return Native.Minimize(window, move.Bounds);
        }
        if (move.State == LayoutState.Maximized && moved && StateOf(window) == LayoutState.Normal && IsOnMonitor(window, move))
        {
            Native.Maximize(window);
            return true;
        }
        if (Native.IsZoomed(window) || Native.IsIconic(window))
            Native.RestoreInBackground(window);
        var target = move.State == LayoutState.Normal ? move.Bounds.Expand(Native.GetInvisibleBorders(window)) : move.Bounds;
        moved = true;
        return Native.SetWindowPos(window, 0, target.Left, target.Top, target.Width, target.Height,
                Native.SWP_NOZORDER | Native.SWP_NOOWNERZORDER | Native.SWP_NOACTIVATE | Native.SWP_ASYNCWINDOWPOS)
            || Marshal.GetLastPInvokeError() != Native.ERROR_ACCESS_DENIED;
    }

    private static bool IsInPlace(nint window, LayoutMove move) => StateOf(window) == move.State && move.State switch
    {
        LayoutState.Maximized => IsOnMonitor(window, move),
        LayoutState.Normal => TryGetVisibleRect(window, out var rect) && rect == move.Bounds,
        _ => true,
    };

    private static bool IsOnMonitor(nint window, LayoutMove move) =>
        Native.GetMonitors().Any(m => m.Handle == Native.GetMonitor(window) && m.Monitor == move.Monitor);

    private static LayoutState StateOf(nint window) =>
        Native.IsIconic(window) ? LayoutState.Minimized
        : Native.IsZoomed(window) ? LayoutState.Maximized
        : LayoutState.Normal;

    private static bool TryGetVisibleRect(nint window, out RectI rect)
    {
        bool ok = Native.TryGetOuterRect(window, out rect);
        var borders = Native.GetInvisibleBorders(window);
        rect = rect.Expand(new Insets(-borders.Left, -borders.Top, -borders.Right, -borders.Bottom));
        return ok;
    }

    private static OpenWindow? Describe(nint window) => WindowSizes.KeyOf(window) is { } kind
        ? new OpenWindow(kind, Native.GetAppId(window), Native.GetInstance(window), Native.GetTitle(window))
        : null;

    /// <summary>A name for messages: the description of the program file, or a part of the identity of a Store app.</summary>
    private static string NameOf(nint window)
    {
        string program = Native.GetProgram(window) ?? "";
        if (!Path.IsPathFullyQualified(program))
            return program.Split('_')[0].Split('.')[^1];
        try
        {
            if (FileVersionInfo.GetVersionInfo(program).FileDescription is { } name && !string.IsNullOrWhiteSpace(name))
                return name.Trim();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Write(e);
        }
        return Path.GetFileNameWithoutExtension(program);
    }

    // Only this Windows account can read the titles in the file.
    private static string? Protect(string title)
    {
        try
        {
            return Convert.ToBase64String(ProtectedData.Protect(
                Encoding.UTF8.GetBytes(title), null, DataProtectionScope.CurrentUser));
        }
        catch (CryptographicException e)
        {
            Log.Write(e);
            return null;
        }
    }

    private static string? Unprotect(string title)
    {
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(
                Convert.FromBase64String(title), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception e) when (e is CryptographicException or FormatException)
        {
            // For example a file from another computer. Layouts work without titles too.
            return null;
        }
    }
}
