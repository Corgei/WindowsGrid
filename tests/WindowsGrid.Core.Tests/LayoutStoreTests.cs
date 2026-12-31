using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class LayoutStoreTests
{
    private static readonly LayoutMonitor Monitor = new("id", "model", 0, 0, 1920, 1040);

    private static WindowLayout Layout(string name, params string[] titles) => new(name, [Monitor],
        [.. titles.Select(t => new LayoutWindow("kind", "app", "1", t, "Program", 0,
            RelativeBounds.From(new RectI(1, 2, 700, 801), Monitor.Area), LayoutState.Maximized))]);

    private static string Reverse(string text) => new([.. text.Reverse()]);

    private static LayoutStore Load(string path, out Exception? error) => LayoutStore.Load(path, Reverse, Reverse, out error);

    [Fact]
    public void Survives_a_restart()
    {
        using var folder = new TempFolder();
        var store = Load(folder["layouts.json"], out _);
        Assert.Null(store.Default);
        store.Set(Layout("Office", "first title", "second title"));
        store.Set(Layout("Laptop", "one"));

        store = Load(folder["layouts.json"], out var error);
        Assert.Null(error);
        Assert.Equal(["Laptop", "Office"], store.Layouts.Select(l => l.Name));
        Assert.Equal("Office", store.Default!.Name);
        Assert.Equal(Layout("Office", "first title", "second title").Windows, store.Default.Windows);
        Assert.Equal([Monitor], store.Default.Monitors);
        Assert.Null(store.Find("laptop")!.Windows[0].Title);
        Assert.DoesNotContain("first title", File.ReadAllText(folder["layouts.json"]));
    }

    [Fact]
    public void Replaces_removes_and_chooses()
    {
        using var folder = new TempFolder();
        var store = Load(folder["layouts.json"], out _);
        store.Set(Layout("A", "x"));
        store.Set(Layout("B", "x"));
        Assert.Equal("Layout 1", store.FreeName("Layout {0}"));
        store.Set(Layout("Layout 1", "x"));
        Assert.Equal("Layout 2", store.FreeName("Layout {0}"));

        store.Set(Layout("a", "x", "y"));
        Assert.Equal(2, store.Find("A")!.Windows.Count);
        Assert.Equal((3, "a"), (store.Layouts.Count, store.Default!.Name));
        store.SetDefault("B");
        Assert.Equal("B", Load(folder["layouts.json"], out _).Default!.Name);
        store.Remove("B");
        Assert.Equal("a", store.Default!.Name);
        store.Remove("a");
        store.Remove("Layout 1");
        Assert.Null(Load(folder["layouts.json"], out _).Default);
    }

    [Fact]
    public void Keeps_a_damaged_file()
    {
        using var folder = new TempFolder();
        File.WriteAllText(folder["layouts.json"], "{ oops");
        var store = Load(folder["layouts.json"], out var error);
        Assert.NotNull(error);
        store.Set(Layout("A", "x"));
        Assert.Equal("{ oops", File.ReadAllText(folder["layouts.json.damaged"]));
        Assert.Single(Load(folder["layouts.json"], out error).Layouts);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("""{ "layouts": [ null, { "name": "x" }, { "name": " ", "monitors": [], "windows": [] } ] }""", 0)]
    [InlineData("""{ "layouts": [ { "name": "x", "monitors": [], "windows": [ { "kind": "a", "name": "a", "monitor": 0, "bounds": { "left": 0, "top": 0, "right": 1, "bottom": 1 } } ] } ] }""", 0)]
    [InlineData("""{ "layouts": [ { "name": "x", "monitors": [], "windows": [] }, { "name": "X", "monitors": [], "windows": [] } ] }""", 1)]
    [InlineData("""{ "layouts": null }""", 0)]
    [InlineData("null", 0)]
    public void Ignores_entries_that_make_no_sense(string json, int count)
    {
        using var folder = new TempFolder();
        File.WriteAllText(folder["layouts.json"], json);
        Assert.Equal(count, Load(folder["layouts.json"], out var error).Layouts.Count);
        Assert.Null(error);
    }

    [Fact]
    public void A_title_that_cannot_be_read_is_left_out()
    {
        using var folder = new TempFolder();
        Load(folder["layouts.json"], out _).Set(Layout("A", "x", "y"));
        var store = LayoutStore.Load(folder["layouts.json"], Reverse, _ => null, out var error);
        Assert.Null(error);
        Assert.All(store.Default!.Windows, w => Assert.Null(w.Title));
    }
}
