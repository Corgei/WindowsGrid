namespace WindowsGrid.Core;

/// <summary>A point in physical screen pixels.</summary>
public readonly record struct PointI(int X, int Y);

/// <summary>A rectangle in physical screen pixels. Right and Bottom are exclusive.</summary>
public readonly record struct RectI(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
    public PointI TopLeft => new(Left, Top);

    /// <summary>Grows each side by the matching side of <paramref name="insets"/>.</summary>
    public RectI Expand(Insets insets) => new(
        Left - insets.Left, Top - insets.Top, Right + insets.Right, Bottom + insets.Bottom);
}

/// <summary>Distance from a window's outer rectangle to its visible frame, per side.</summary>
public readonly record struct Insets(int Left, int Top, int Right, int Bottom)
{
    public static Insets Between(RectI outer, RectI visible) => new(
        visible.Left - outer.Left, visible.Top - outer.Top,
        outer.Right - visible.Right, outer.Bottom - visible.Bottom);
}

/// <summary>A zero-based cell of the grid.</summary>
public readonly record struct Cell(int Column, int Row);

/// <summary>An inclusive block of cells.</summary>
public readonly record struct CellSpan(int FirstColumn, int FirstRow, int LastColumn, int LastRow)
{
    /// <summary>The block between two cells, whichever direction it was dragged in.</summary>
    public static CellSpan Between(Cell a, Cell b) => new(
        Math.Min(a.Column, b.Column), Math.Min(a.Row, b.Row),
        Math.Max(a.Column, b.Column), Math.Max(a.Row, b.Row));
}
