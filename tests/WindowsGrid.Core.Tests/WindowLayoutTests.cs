using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class WindowLayoutTests
{
    private static readonly LayoutMonitor Main = new("main#1", "MAIN", 0, 0, 1920, 1040);
    private static readonly LayoutMonitor Side = new("side#1", "SIDE", 1920, 0, 4480, 1400);

    private static LayoutWindow Saved(string kind, string? title = null, int monitor = 0, string? appId = null,
        string? instance = null, RelativeBounds? bounds = null, LayoutState state = LayoutState.Normal) =>
        new(kind, appId, instance, title, kind, monitor, bounds ?? new RelativeBounds(0, 0, 0.5, 1), state);

    private static OpenWindow Open(string kind, string title = "", string? appId = null, string? instance = null) =>
        new(kind, appId, instance, title);

    /// <summary>For each saved window the index of the open window, or -1.</summary>
    private static int[] Match(LayoutWindow[] saved, OpenWindow[] open, bool same = false)
    {
        // The left edge tells which saved window a move belongs to.
        var windows = saved.Select((w, i) => w with { Bounds = new RelativeBounds(i / 100.0, 0, 1, 1) }).ToList();
        var area = new LayoutMonitor("m", "m", 0, 0, 100, 100);
        var plan = new WindowLayout("x", [area], windows).Plan([area], open, same);
        return [.. windows.Select((_, i) => plan.Moves.FirstOrDefault(m => m.Bounds.Left == i)?.Window ?? -1)];
    }

    [Fact]
    public void Unchanged_monitors_give_the_same_pixels()
    {
        for (int left = 1900; left < 2700; left++)
        {
            var rect = new RectI(left, 13, left + 517, 1277);
            Assert.Equal(rect, RelativeBounds.From(rect, Side.Area).On(Side.Area));
        }
    }

    [Fact]
    public void Neighbours_still_touch_on_another_resolution()
    {
        var grid = new GridLayout(Main.Area, 7, 3);
        var small = new RectI(-1367, 5, 0, 733);
        for (int column = 0; column < 6; column++)
        {
            var left = RelativeBounds.From(grid.BoundsOf(new CellSpan(0, 0, column, 1)), Main.Area).On(small);
            var right = RelativeBounds.From(grid.BoundsOf(new CellSpan(column + 1, 0, 6, 1)), Main.Area).On(small);
            Assert.Equal(left.Right, right.Left);
            Assert.Equal((small.Left, small.Right), (left.Left, right.Right));
        }
    }

    [Fact]
    public void Programs_are_never_mixed_up() =>
        Assert.Equal([1, -1, 0], Match([Saved("a"), Saved("b"), Saved("c")], [Open("c"), Open("a"), Open("d")]));

    [Fact]
    public void The_same_window_wins_over_its_title() => Assert.Equal([1, 0], Match(
        [Saved("a", "One", instance: "1"), Saved("a", "Two", instance: "2")],
        [Open("a", "One", instance: "2"), Open("a", "Two", instance: "1")]));

    [Fact]
    public void Titles_tell_windows_of_one_program_apart()
    {
        Assert.Equal([1, 0], Match(
            [Saved("a", "Budget.xlsx - Excel"), Saved("a", "Plan.xlsx - Excel")],
            [Open("a", "Plan.xlsx - Excel"), Open("a", "Budget.xlsx - Excel")]));
        // A counter or a mark for unsaved changes does not matter.
        Assert.Equal([1, 0], Match(
            [Saved("a", "(3) Inbox - Mail"), Saved("a", "Notes")],
            [Open("a", "*Notes"), Open("a", "(12) Inbox - Mail")]));
        // The most similar title.
        Assert.Equal([1, 0], Match(
            [Saved("a", "main.cs - Shop - Editor"), Saved("a", "a.cs - Blog - Editor")],
            [Open("a", "b.cs - Blog - Editor"), Open("a", "cart.cs - Shop - Editor")]));
    }

    [Fact]
    public void Without_a_hint_the_order_decides() => Assert.Equal([0, 1, -1], Match(
        [Saved("a", "x"), Saved("a", "y"), Saved("a", "z")], [Open("a", "p"), Open("a", "q")]));

    [Fact]
    public void Browser_profiles_and_web_apps_stay_apart()
    {
        Assert.Equal([1, 0], Match(
            [Saved("a", "News", appId: "p1"), Saved("a", "Mail", appId: "p2")],
            [Open("a", "News", appId: "p2"), Open("a", "Mail", appId: "p1")]));
        Assert.Equal([-1], Match([Saved("a", appId: "p1")], [Open("a", appId: "p2")]));
        // Some programs set the identity late.
        Assert.Equal([0], Match([Saved("a", appId: "p1")], [Open("a")]));
    }

    [Fact]
    public void Undo_moves_only_the_same_windows() => Assert.Equal([1, -1], Match(
        [Saved("a", instance: "1"), Saved("a", instance: "2")],
        [Open("a", instance: "3"), Open("a", instance: "1")], same: true));

    [Fact]
    public void A_missing_monitor_leaves_its_windows_alone()
    {
        var layout = new WindowLayout("x", [Main, Side],
            [Saved("a", "Left", 0), Saved("a", "Right", 1), Saved("b", null, 1)]);
        var plan = layout.Plan([Main], [Open("a", "Right"), Open("a", "Left")]);
        Assert.Equal(1, Assert.Single(plan.Moves).Window);
        Assert.Equal(1, plan.WithoutMonitor);
        Assert.Equal("b", Assert.Single(plan.Missing).Kind);
    }

    [Fact]
    public void Monitors_are_found_on_another_connector()
    {
        var layout = new WindowLayout("x", [Main, Side], [Saved("a", monitor: 1), Saved("b", monitor: 0)]);
        var side = Side with { Id = "side#2", Left = -2560, Right = 0 };
        var plan = layout.Plan([side, Main], [Open("a"), Open("b")]);
        Assert.Equal([side, Main], plan.Moves.Select(m => m.Monitor));
        Assert.Equal(new RectI(-2560, 0, -1280, 1400), plan.Moves[0].Bounds);
    }

    [Fact]
    public void Twin_monitors_keep_their_places()
    {
        var left = new LayoutMonitor("1", "TWIN", 0, 0, 100, 100);
        var right = new LayoutMonitor("2", "TWIN", 100, 0, 200, 100);
        var layout = new WindowLayout("x", [left, right], [Saved("a", monitor: 0), Saved("b", monitor: 1)]);
        var plan = layout.Plan([right with { Id = "8" }, left with { Id = "9" }], [Open("a"), Open("b")]);
        Assert.Equal([0, 100], plan.Moves.Select(m => m.Bounds.Left));
    }

    [Fact]
    public void Keeps_only_the_titles_that_are_needed()
    {
        var layout = new WindowLayout("x", [Main], [Saved("a", "1"), Saved("b", "secret"), Saved("a", "2")]);
        Assert.Equal(["1", null, "2"], layout.WithNeededTitles().Windows.Select(w => w.Title));
    }
}
