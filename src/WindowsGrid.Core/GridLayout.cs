namespace WindowsGrid.Core;

/// <summary>A grid of columns and rows laid over one monitor's work area.</summary>
public sealed record GridLayout
{
    public const int MinCells = 1;
    public const int MaxCells = 64;

    public GridLayout(RectI area, int columns, int rows)
    {
        if (area.Width <= 0 || area.Height <= 0)
            throw new ArgumentException("The area is empty.", nameof(area));
        Area = area;
        // A cell is never narrower than one pixel.
        Columns = Math.Clamp(columns, MinCells, Math.Min(MaxCells, area.Width));
        Rows = Math.Clamp(rows, MinCells, Math.Min(MaxCells, area.Height));
    }

    public RectI Area { get; }
    public int Columns { get; }
    public int Rows { get; }

    /// <summary>
    /// Builds the layout for a monitor. In portrait orientation the column and row counts swap,
    /// when <paramref name="transposeOnPortrait"/> is on.
    /// </summary>
    public static GridLayout ForMonitor(RectI area, int columns, int rows, bool transposeOnPortrait) =>
        transposeOnPortrait && area.Height > area.Width
            ? new GridLayout(area, rows, columns)
            : new GridLayout(area, columns, rows);

    /// <summary>The cell under a point. Points outside the area give the nearest cell.</summary>
    public Cell CellAt(PointI point) => new(
        IndexAt(point.X - Area.Left, Area.Width, Columns),
        IndexAt(point.Y - Area.Top, Area.Height, Rows));

    /// <summary>The cell whose top-left corner is closest to a point.</summary>
    public Cell NearestCorner(PointI point) => new(
        NearestIndex(point.X - Area.Left, Area.Width, Columns),
        NearestIndex(point.Y - Area.Top, Area.Height, Rows));

    public PointI CornerOf(Cell cell) => new(
        Area.Left + Edge(cell.Column, Area.Width, Columns),
        Area.Top + Edge(cell.Row, Area.Height, Rows));

    /// <summary>
    /// The pixels a block covers. Neighbouring blocks share an edge, so no gap or overlap
    /// appears when the area does not divide evenly.
    /// </summary>
    public RectI BoundsOf(CellSpan span) => new(
        Area.Left + Edge(span.FirstColumn, Area.Width, Columns),
        Area.Top + Edge(span.FirstRow, Area.Height, Rows),
        Area.Left + Edge(span.LastColumn + 1, Area.Width, Columns),
        Area.Top + Edge(span.LastRow + 1, Area.Height, Rows));

    /// <summary>
    /// The block a window covers when it has the given size and starts at <paramref name="start"/>,
    /// pulled back so that it stays inside the grid where it fits.
    /// </summary>
    public CellSpan SpanForSize(Cell start, int width, int height)
    {
        int columns = CellsFor(width, Area.Width, Columns);
        int rows = CellsFor(height, Area.Height, Rows);
        int column = Math.Clamp(start.Column, 0, Columns - columns);
        int row = Math.Clamp(start.Row, 0, Rows - rows);
        return new CellSpan(column, row, column + columns - 1, row + rows - 1);
    }

    private static int Edge(int index, int length, int count) => (int)((long)length * index / count);

    private static int IndexAt(int offset, int length, int count)
    {
        offset = Math.Clamp(offset, 0, length - 1);
        int index = (int)((long)offset * count / length);
        // Edges are rounded down, so the estimate can be one cell short.
        while (index + 1 < count && Edge(index + 1, length, count) <= offset)
            index++;
        return index;
    }

    private static int NearestIndex(int offset, int length, int count) =>
        (int)Math.Clamp(Math.Round((double)offset * count / length, MidpointRounding.AwayFromZero), 0, count - 1);

    private static int CellsFor(int size, int length, int count) =>
        (int)Math.Clamp(Math.Round((double)size * count / length, MidpointRounding.AwayFromZero), 1, count);
}
