using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+Key:8", HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, 8)]
    [InlineData("Win+Shift+Key:82", HotkeyModifiers.Win | HotkeyModifiers.Shift, 82)]
    public void Reads_and_writes_the_stored_form(string text, HotkeyModifiers modifiers, int key)
    {
        Assert.True(Hotkey.TryParse(text, out var hotkey));
        Assert.Equal(new Hotkey(modifiers, key), hotkey);
        Assert.Equal(text, hotkey.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Key:8")]
    [InlineData("Shift+Key:65")]
    [InlineData("Ctrl+Key:999")]
    [InlineData("Ctrl+Key:0")]
    [InlineData("Ctrl+Mouse:Right")]
    public void Refuses_what_would_block_typing_or_is_no_key(string? text) =>
        Assert.False(Hotkey.TryParse(text, out _));

    [Fact]
    public void Settings_repair_a_bad_hotkey_but_keep_none()
    {
        Assert.Equal("Ctrl+Alt+Key:8", Settings.Parse("{}").ResetHotkey);
        Assert.Equal("Ctrl+Alt+Key:8", Settings.Parse("""{ "resetHotkey": "x" }""").ResetHotkey);
        Assert.Equal("Ctrl+Alt+Key:8", Settings.Parse("""{ "resetHotkey": null }""").ResetHotkey);
        Assert.Equal("", Settings.Parse("""{ "resetHotkey": "" }""").ResetHotkey);
    }
}
