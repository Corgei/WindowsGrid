using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace WindowsGrid.Core;

public enum LayoutState
{
    Normal,
    Maximized,
    Minimized,
}

/// <summary>A monitor and its work area in physical pixels.</summary>
/// <param name="Id">Names the monitor on one connector.</param>
/// <param name="Model">Names the monitor on any connector: the model, with the serial number if there is one.</param>
public sealed record LayoutMonitor(string Id, string Model, int Left, int Top, int Right, int Bottom)
{
    [JsonIgnore]
    public RectI Area => new(Left, Top, Right, Bottom);
}

/// <summary>
/// The edges of a window as parts of the work area. Windows that share an edge still share it on
/// another resolution, and on an unchanged monitor the pixels come out exactly.
/// </summary>
public sealed record RelativeBounds(double Left, double Top, double Right, double Bottom)
{
    public static RelativeBounds From(RectI rect, RectI area) => new(
        (double)(rect.Left - area.Left) / area.Width, (double)(rect.Top - area.Top) / area.Height,
        (double)(rect.Right - area.Left) / area.Width, (double)(rect.Bottom - area.Top) / area.Height);

    public RectI On(RectI area) => new(
        area.Left + Scale(Left, area.Width), area.Top + Scale(Top, area.Height),
        area.Left + Scale(Right, area.Width), area.Top + Scale(Bottom, area.Height));

    private static int Scale(double part, int length) => (int)Math.Round(part * length, MidpointRounding.AwayFromZero);
}

/// <summary>What is known about a window that is open now.</summary>
/// <param name="Kind">The program and window class, see <see cref="OriginalSizes.KeyFor"/>.</param>
/// <param name="AppId">The identity that the program gave the window, for example a browser profile.</param>
/// <param name="Instance">Names this very window until it closes.</param>
public sealed record OpenWindow(string Kind, string? AppId, string? Instance, string Title);

/// <summary>A window in a layout.</summary>
/// <param name="Name">The program, for messages.</param>
/// <param name="Monitor">The index in <see cref="WindowLayout.Monitors"/>.</param>
/// <param name="Bounds">
/// The visible frame. For a maximized or minimized window the outer bounds that it returns to.
/// </param>
public sealed record LayoutWindow(
    string Kind, string? AppId, string? Instance, string? Title, string Name,
    int Monitor, RelativeBounds Bounds, LayoutState State);

/// <summary>Where one of the open windows belongs.</summary>
/// <param name="Window">The index in the list of open windows.</param>
public sealed record LayoutMove(int Window, LayoutMonitor Monitor, RectI Bounds, LayoutState State);

/// <param name="Missing">Windows of the layout that are not open.</param>
/// <param name="WithoutMonitor">Open windows that stay where they are, because their monitor is not connected.</param>
public sealed record LayoutPlan(
    IReadOnlyList<LayoutMove> Moves, IReadOnlyList<LayoutWindow> Missing, int WithoutMonitor);

/// <summary>Windows and their places, under a name.</summary>
public sealed partial record WindowLayout(
    string Name, IReadOnlyList<LayoutMonitor> Monitors, IReadOnlyList<LayoutWindow> Windows)
{
    /// <summary>
    /// Drops the titles that are not needed. A title can be private, and it only helps to tell
    /// several windows of one program apart.
    /// </summary>
    public WindowLayout WithNeededTitles()
    {
        var several = Windows.GroupBy(w => w.Kind).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        return this with { Windows = [.. Windows.Select(w => several.Contains(w.Kind) ? w : w with { Title = null })] };
    }

    /// <summary>Finds the window and the monitor for each place in the layout.</summary>
    /// <param name="sameWindowsOnly">Leave out windows that were opened later.</param>
    public LayoutPlan Plan(
        IReadOnlyList<LayoutMonitor> monitors, IReadOnlyList<OpenWindow> open, bool sameWindowsOnly = false)
    {
        var windows = MatchWindows(open, sameWindowsOnly);
        var places = MatchMonitors(monitors);
        var moves = new List<LayoutMove>();
        var missing = new List<LayoutWindow>();
        int withoutMonitor = 0;
        for (int i = 0; i < Windows.Count; i++)
        {
            var saved = Windows[i];
            if (windows[i] is not { } window)
                missing.Add(saved);
            else if (places[saved.Monitor] is not { } monitor)
                withoutMonitor++;
            else
                moves.Add(new LayoutMove(window, monitor, saved.Bounds.On(monitor.Area), saved.State));
        }
        return new LayoutPlan(moves, missing, withoutMonitor);
    }

    private int?[] MatchWindows(IReadOnlyList<OpenWindow> open, bool sameWindowsOnly)
    {
        var result = new int?[Windows.Count];
        var pairs =
            from saved in Enumerable.Range(0, Windows.Count)
            from now in Enumerable.Range(0, open.Count)
            let score = Score(Windows[saved], open[now])
            where score >= (sameWindowsOnly ? SameWindow : 0)
            // Equal scores leave the order from front to back.
            orderby score descending, saved, now
            select (saved, now);
        var taken = new HashSet<int>();
        foreach (var (saved, now) in pairs)
        {
            if (result[saved] is null && taken.Add(now))
                result[saved] = now;
        }
        return result;
    }

    private const double SameWindow = 100, SameAppId = 10, SameTitle = 2;

    /// <returns>A negative number when the window cannot be the saved one.</returns>
    private static double Score(LayoutWindow saved, OpenWindow now)
    {
        if (saved.Kind != now.Kind)
            return -1;
        if (saved.Instance is not null && saved.Instance == now.Instance)
            return SameWindow;
        if (saved.AppId is not null && now.AppId is not null && saved.AppId != now.AppId)
            return -1;
        return (saved.AppId is not null && saved.AppId == now.AppId ? SameAppId : 0) + CompareTitles(saved.Title, now.Title);
    }

    private static double CompareTitles(string? saved, string now)
    {
        if (saved is null)
            return 0;
        saved = Unread().Replace(saved, "").Trim();
        now = Unread().Replace(now, "").Trim();
        if (string.Equals(saved, now, StringComparison.OrdinalIgnoreCase))
            return SameTitle;
        // The part of the words that both titles have, below 1.
        var first = Words(saved);
        var second = Words(now);
        return first.Count + second.Count == 0
            ? 0
            : 2.0 * first.Intersect(second).Count() / (first.Count + second.Count + 1);
    }

    private static HashSet<string> Words(string text) =>
        [.. Word().Matches(text.ToLowerInvariant()).Select(m => m.Value)];

    private LayoutMonitor?[] MatchMonitors(IReadOnlyList<LayoutMonitor> now)
    {
        var result = new LayoutMonitor?[Monitors.Count];
        var free = now.ToList();
        Match((saved, m) => saved.Id != "" && saved.Id == m.Id);
        Match((saved, m) => saved.Model == m.Model);
        return result;

        void Match(Func<LayoutMonitor, LayoutMonitor, bool> same)
        {
            // Of several monitors of one model, the one that stands in the same place comes first.
            var pairs = (
                from i in Enumerable.Range(0, Monitors.Count)
                from m in free
                where result[i] is null && same(Monitors[i], m)
                orderby Distance(Monitors[i].Area, m.Area), i
                select (i, m)).ToList();
            foreach (var (i, m) in pairs)
            {
                if (result[i] is null && free.Remove(m))
                    result[i] = m;
            }
        }
    }

    private static long Distance(RectI a, RectI b) =>
        Math.Abs((long)a.Left - b.Left) + Math.Abs((long)a.Top - b.Top);

    // Counters such as "(3)", and the marks of an unsaved document.
    [GeneratedRegex(@"\(\d+\+?\)|^[*●•]\s*|[*●•]$")]
    private static partial Regex Unread();

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Word();
}
