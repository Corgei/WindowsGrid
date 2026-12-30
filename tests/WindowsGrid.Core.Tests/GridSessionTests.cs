using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class GridSessionTests
{
    // Two 1200x600 monitors side by side: with 12x6 every cell is 100x100.
    private static GridLayout LayoutAt(PointI p) =>
        new(p.X < 1200 ? new RectI(0, 0, 1200, 600) : new RectI(1200, 0, 2400, 600), 12, 6);

    private static readonly RectI Window = new(130, 140, 530, 340);

    private static GridSession Start(int x, int y, GridPhase phase = GridPhase.SelectStart) =>
        new(LayoutAt, Window, new PointI(x, y), phase);

    [Fact]
    public void Documented_gesture_selects_a_start_and_then_resizes()
    {
        var session = Start(250, 150);
        Assert.Equal(new RectI(200, 100, 600, 300), session.Placement.Bounds);
        Assert.False(session.Placement.Resizes);

        session.MoveCursor(new PointI(350, 210));
        session.EndSelectStart();
        session.MoveCursor(new PointI(799, 599));

        Assert.Equal(GridPhase.Resize, session.Phase);
        Assert.True(session.Placement.Resizes);
        Assert.Equal(new RectI(300, 200, 800, 600), session.Placement.Bounds);
        Assert.Equal(new Cell(3, 2), session.Placement.Start);
    }

    [Fact]
    public void Resizing_works_towards_the_top_left()
    {
        var session = Start(850, 450);
        session.EndSelectStart();
        session.MoveCursor(new PointI(610, 310));
        Assert.Equal(new RectI(600, 300, 900, 500), session.Placement.Bounds);
    }

    [Fact]
    public void Pressing_resize_again_picks_a_new_start()
    {
        var session = Start(50, 50);
        session.EndSelectStart();
        session.MoveCursor(new PointI(550, 350));
        session.BeginSelectStart();
        session.EndSelectStart();
        session.MoveCursor(new PointI(750, 450));
        Assert.Equal(new RectI(500, 300, 800, 500), session.Placement.Bounds);
    }

    [Fact]
    public void Resizing_stays_on_the_monitor_of_the_start_cell()
    {
        var session = Start(1050, 50);
        session.EndSelectStart();
        session.MoveCursor(new PointI(1900, 250));
        Assert.Equal(new RectI(1000, 0, 1200, 300), session.Placement.Bounds);
    }

    [Fact]
    public void Selecting_a_start_follows_the_cursor_to_another_monitor()
    {
        var session = Start(50, 50);
        session.MoveCursor(new PointI(1310, 50));
        session.EndSelectStart();
        Assert.Equal(new RectI(1300, 0, 1400, 100), session.Placement.Bounds);
    }

    [Fact]
    public void Move_mode_keeps_the_size_and_steps_along_the_grid()
    {
        var session = Start(330, 150, GridPhase.Move);
        Assert.Equal(new RectI(100, 100, 500, 300), session.Placement.Bounds);
        Assert.False(session.MoveCursor(new PointI(340, 150)));
        Assert.True(session.MoveCursor(new PointI(430, 250)));
        Assert.Equal(new RectI(200, 200, 600, 400), session.Placement.Bounds);
        Assert.False(session.Placement.Resizes);
    }

    [Fact]
    public void Move_mode_keeps_the_window_inside_the_monitor()
    {
        var session = Start(330, 150, GridPhase.Move);
        session.MoveCursor(new PointI(1199, 599));
        Assert.Equal(new RectI(800, 400, 1200, 600), session.Placement.Bounds);
    }

    [Fact]
    public void Move_after_resize_carries_the_new_size()
    {
        var session = Start(50, 50);
        session.EndSelectStart();
        session.MoveCursor(new PointI(250, 150));
        session.BeginMove(session.Placement.Bounds);
        session.MoveCursor(new PointI(450, 250));
        Assert.Equal(new RectI(200, 100, 500, 300), session.Placement.Bounds);
    }
}
