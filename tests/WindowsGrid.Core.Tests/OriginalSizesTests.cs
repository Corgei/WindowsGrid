using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class OriginalSizesTests
{
    private static readonly RectI Work = new(0, 0, 1920, 1040);

    [Fact]
    public void Keeps_the_first_size_until_the_user_sets_another()
    {
        using var folder = new TempFolder();
        var first = new WindowBounds(10, 20, 800, 600, 96);
        var second = first with { Width = 500 };
        var sizes = OriginalSizes.Load(folder["sizes.json"], out _);
        Assert.Null(sizes.Find("a"));
        sizes.RecordFirst("a", first);
        sizes.RecordFirst("a", second);

        sizes = OriginalSizes.Load(folder["sizes.json"], out var error);
        Assert.Null(error);
        Assert.Equal(first, sizes.Find("a"));
        sizes.Set("a", second);
        Assert.Equal(second, OriginalSizes.Load(folder["sizes.json"], out _).Find("a"));
    }

    [Fact]
    public void Survives_a_damaged_file()
    {
        using var folder = new TempFolder();
        File.WriteAllText(folder["sizes.json"], "{ oops");
        var sizes = OriginalSizes.Load(folder["sizes.json"], out var error);
        Assert.NotNull(error);
        sizes.RecordFirst("a", new WindowBounds(0, 0, 1, 1, 96));

        File.WriteAllText(folder["sizes.json"],
            """{ "a": null, "b": { "width": 0, "height": 5, "dpi": 96 }, "c": { "width": 5, "height": 5, "dpi": 96 } }""");
        sizes = OriginalSizes.Load(folder["sizes.json"], out error);
        Assert.Null(error);
        Assert.Equal((true, true, false), (sizes.Find("a") is null, sizes.Find("b") is null, sizes.Find("c") is null));
    }

    [Theory]
    [InlineData(@"C:\Apps\app-1.0.9\Chat.exe", "Chrome_WidgetWin_1", @"c:\apps\app-1.1.10\chat.exe", "Chrome_WidgetWin_1", true)]
    [InlineData(@"C:\a.exe", "HwndWrapper[a;;1f]", @"C:\a.exe", "HwndWrapper[a;;2e]", true)]
    [InlineData(@"C:\a.exe", "Afx:00400000:b", @"C:\a.exe", "Afx:7ff00000:b", true)]
    [InlineData(@"C:\a.exe", "Main", @"C:\b.exe", "Main", false)]
    [InlineData(@"C:\a.exe", "Main", @"C:\a.exe", "Tool", false)]
    public void Recognizes_a_window_after_a_restart_or_update(
        string program1, string class1, string program2, string class2, bool same) =>
        Assert.Equal(same, OriginalSizes.KeyFor(program1, class1) == OriginalSizes.KeyFor(program2, class2));

    [Fact]
    public void Returns_the_same_bounds_on_the_same_monitor()
    {
        var rect = new RectI(-7, 0, 960, 1047);
        Assert.Equal(rect, WindowBounds.From(rect, 96).FitInto(Work, 96));
    }

    [Fact]
    public void Follows_the_scale_of_the_monitor() =>
        Assert.Equal(new RectI(100, 100, 700, 550), new WindowBounds(100, 100, 400, 300, 96).FitInto(Work, 144));

    [Theory]
    [InlineData(5000, -900, 800, 600)]
    [InlineData(-3000, 3000, 800, 600)]
    [InlineData(0, 0, 9000, 9000)]
    public void Stays_reachable_when_a_monitor_is_gone(int left, int top, int width, int height)
    {
        var rect = new WindowBounds(left, top, width, height, 96).FitInto(Work, 96);
        Assert.InRange(rect.Left, -8, 1920);
        Assert.InRange(rect.Top, 0, 1040);
        Assert.InRange(rect.Right, 0, 1928);
        Assert.InRange(rect.Bottom, 0, 1048);
    }
}
