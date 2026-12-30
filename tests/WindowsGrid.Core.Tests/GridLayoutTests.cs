using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class GridLayoutTests
{
    private static readonly RectI FullHd = new(0, 0, 1920, 1040);

    [Theory]
    [InlineData(1920, 1040, 12, 6)]
    [InlineData(1366, 728, 12, 6)]
    [InlineData(2560, 1392, 7, 5)]
    [InlineData(1921, 1039, 64, 64)]
    public void Cells_tile_the_area_without_gaps(int width, int height, int columns, int rows)
    {
        var grid = new GridLayout(new RectI(-300, 40, width - 300, height + 40), columns, rows);
        int x = grid.Area.Left;
        for (int c = 0; c < grid.Columns; c++)
        {
            var cell = grid.BoundsOf(new CellSpan(c, 0, c, grid.Rows - 1));
            Assert.Equal(x, cell.Left);
            Assert.Equal(grid.Area.Bottom, cell.Bottom);
            x = cell.Right;
        }
        Assert.Equal(grid.Area.Right, x);
    }

    [Fact]
    public void Every_pixel_maps_to_the_cell_that_contains_it()
    {
        var grid = new GridLayout(new RectI(-1366, 0, 0, 728), 12, 7);
        for (int x = -1366; x < 0; x++)
        {
            var cell = grid.CellAt(new PointI(x, 5));
            var bounds = grid.BoundsOf(CellSpan.Between(cell, cell));
            Assert.InRange(x, bounds.Left, bounds.Right - 1);
        }
    }

    [Fact]
    public void Points_outside_the_area_clamp_to_the_nearest_cell()
    {
        var grid = new GridLayout(FullHd, 12, 6);
        Assert.Equal(new Cell(0, 0), grid.CellAt(new PointI(-50, -50)));
        Assert.Equal(new Cell(11, 5), grid.CellAt(new PointI(5000, 5000)));
    }

    [Fact]
    public void Portrait_monitors_swap_columns_and_rows()
    {
        var portrait = new RectI(0, 0, 1080, 1880);
        var transposed = GridLayout.ForMonitor(portrait, 12, 6, transposeOnPortrait: true);
        Assert.Equal((6, 12), (transposed.Columns, transposed.Rows));
        var fixedGrid = GridLayout.ForMonitor(portrait, 12, 6, transposeOnPortrait: false);
        Assert.Equal((12, 6), (fixedGrid.Columns, fixedGrid.Rows));
        var landscape = GridLayout.ForMonitor(FullHd, 12, 6, transposeOnPortrait: true);
        Assert.Equal((12, 6), (landscape.Columns, landscape.Rows));
    }
}
