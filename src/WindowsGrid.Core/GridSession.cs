namespace WindowsGrid.Core;

public enum GridPhase
{
    /// <summary>The resize input is held: the cursor picks the starting cell.</summary>
    SelectStart,

    /// <summary>The resize input was released: the window spans from the starting cell to the cursor.</summary>
    Resize,

    /// <summary>The move input was pressed: the window keeps its size and steps along the grid.</summary>
    Move,
}

/// <summary>Where the window should go.</summary>
/// <param name="Layout">The grid the placement belongs to.</param>
/// <param name="Span">The cells to highlight.</param>
/// <param name="Start">The starting cell, for the start marker on the overlay.</param>
/// <param name="Bounds">Target of the window's visible frame.</param>
/// <param name="Resizes">False when only the top-left corner of <paramref name="Bounds"/> applies.</param>
public sealed record GridPlacement(GridLayout Layout, CellSpan Span, Cell Start, RectI Bounds, bool Resizes);

/// <summary>
/// The snap gesture, from entering grid mode until the left button is released.
/// Knows nothing about the operating system, so other platforms can reuse it.
/// </summary>
public sealed class GridSession
{
    private readonly Func<PointI, GridLayout> _layoutAt;
    private GridLayout _layout;
    private RectI _window;
    private PointI _cursor;
    private PointI _grabOffset;
    private Cell _start;

    /// <param name="layoutAt">Gives the grid of the monitor that contains a point.</param>
    /// <param name="window">The visible frame of the window when grid mode starts.</param>
    /// <param name="cursor">The cursor position when grid mode starts.</param>
    /// <param name="phase">SelectStart or Move, depending on the input that was pressed.</param>
    public GridSession(Func<PointI, GridLayout> layoutAt, RectI window, PointI cursor, GridPhase phase)
    {
        if (phase == GridPhase.Resize)
            throw new ArgumentException("A session starts by selecting a cell or by moving.", nameof(phase));
        _layoutAt = layoutAt;
        _window = window;
        _cursor = cursor;
        _layout = layoutAt(cursor);
        Placement = null!;
        if (phase == GridPhase.Move)
            BeginMove(window);
        else
            BeginSelectStart();
    }

    public GridPhase Phase { get; private set; }

    public GridPlacement Placement { get; private set; }

    /// <summary>The resize input went down. Picks a new starting cell, also later in the gesture.</summary>
    public void BeginSelectStart()
    {
        Phase = GridPhase.SelectStart;
        Update();
    }

    /// <summary>The resize input went up.</summary>
    public void EndSelectStart()
    {
        if (Phase != GridPhase.SelectStart)
            return;
        Phase = GridPhase.Resize;
        Update();
    }

    /// <summary>The move input went down.</summary>
    /// <param name="window">The window's current visible frame.</param>
    public void BeginMove(RectI window)
    {
        Phase = GridPhase.Move;
        _window = window;
        // The cursor can be outside the window after a resize. Keep it on the window so that it
        // does not trail behind at a distance.
        _grabOffset = new PointI(
            Math.Clamp(_cursor.X - window.Left, 0, Math.Max(0, window.Width)),
            Math.Clamp(_cursor.Y - window.Top, 0, Math.Max(0, window.Height)));
        Update();
    }

    /// <summary>The cursor moved.</summary>
    /// <returns>True when the placement changed.</returns>
    public bool MoveCursor(PointI cursor)
    {
        _cursor = cursor;
        var before = Placement;
        Update();
        return before != Placement;
    }

    private void Update()
    {
        // While resizing, the window stays on the monitor that holds its starting cell.
        if (Phase != GridPhase.Resize)
            _layout = _layoutAt(_cursor);

        switch (Phase)
        {
            case GridPhase.SelectStart:
                _start = _layout.CellAt(_cursor);
                Placement = new GridPlacement(
                    _layout, CellSpan.Between(_start, _start), _start, KeepSizeAt(_start), Resizes: false);
                break;

            case GridPhase.Resize:
                var span = CellSpan.Between(_start, _layout.CellAt(_cursor));
                Placement = new GridPlacement(_layout, span, _start, _layout.BoundsOf(span), Resizes: true);
                break;

            case GridPhase.Move:
                var corner = new PointI(_cursor.X - _grabOffset.X, _cursor.Y - _grabOffset.Y);
                var moved = _layout.SpanForSize(_layout.NearestCorner(corner), _window.Width, _window.Height);
                _start = new Cell(moved.FirstColumn, moved.FirstRow);
                Placement = new GridPlacement(_layout, moved, _start, KeepSizeAt(_start), Resizes: false);
                break;
        }
    }

    private RectI KeepSizeAt(Cell cell)
    {
        var corner = _layout.CornerOf(cell);
        return new RectI(corner.X, corner.Y, corner.X + _window.Width, corner.Y + _window.Height);
    }
}
