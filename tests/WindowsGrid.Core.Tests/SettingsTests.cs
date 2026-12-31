using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class SettingsTests
{
    [Fact]
    public void Survives_a_round_trip()
    {
        var settings = new Settings { Columns = 8, BlurBackground = true, GridColor = "#123ABC" };
        Assert.Equal(settings.ToJson(), settings.Clone().ToJson());
    }

    [Fact]
    public void Missing_and_invalid_values_are_repaired()
    {
        var settings = Settings.Parse("""
            { "columns": 0, "rows": 900, "gridColor": "red", "overlayOpacity": 7,
              "resizeInputs": ["Mouse:Left", null], "moveInputs": null }
            """);
        Assert.Equal((1, 64), (settings.Columns, settings.Rows));
        Assert.Equal("#FFFFFF", settings.GridColor);
        Assert.Equal(1, settings.OverlayOpacity);
        Assert.Equal([Settings.MouseRight, Settings.KeySpace], settings.ResizeInputs);
        Assert.Empty(settings.MoveInputs);
    }

    [Fact]
    public void The_grid_covers_the_window_unless_turned_off()
    {
        Assert.True(Settings.Parse("{}").CoverWindow);
        Assert.False(Settings.Parse("""{ "coverWindow": false }""").CoverWindow);
    }

    [Fact]
    public void One_input_never_has_two_jobs()
    {
        var settings = new Settings { ResizeInputs = ["Key:32"], MoveInputs = ["Key:32", "Key:162"] };
        settings.Normalize();
        Assert.Equal(["Key:162"], settings.MoveInputs);
    }

    [Fact]
    public void Two_commands_never_share_a_hotkey()
    {
        Assert.Equal("Ctrl+Alt+Key:36", Settings.Parse("""{ "layoutHotkey": "Key:1" }""").LayoutHotkey);
        Assert.Equal("", Settings.Parse("""{ "resetHotkey": "Ctrl+Alt+Key:36" }""").LayoutHotkey);
    }

    [Fact]
    public void Saves_and_loads_a_file()
    {
        string path = Path.Combine(Path.GetTempPath(), $"wg-{Guid.NewGuid():N}.json");
        try
        {
            new Settings { Rows = 9 }.Save(path);
            new Settings { Rows = 10 }.Save(path);
            Assert.Equal(10, Settings.Load(path).Rows);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
