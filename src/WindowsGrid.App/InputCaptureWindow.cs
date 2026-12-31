using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>Waits for one key or mouse button, or for a hotkey.</summary>
internal sealed class InputCaptureWindow : Window
{
    private readonly bool _hotkey;

    /// <param name="hotkey">Accept a key with modifiers instead of a single key or button.</param>
    public InputCaptureWindow(bool hotkey = false)
    {
        _hotkey = hotkey;
        Title = Strings.Input_Title;
        Width = 340;
        Height = 130;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = new TextBlock
        {
            Text = hotkey ? Strings.Input_HotkeyPrompt : Strings.Input_Prompt,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    /// <summary>The captured input in the format of the settings file.</summary>
    public string? Input { get; private set; }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
            DialogResult = false;
        else if (_hotkey)
            TryAcceptHotkey(key);
        else if (KeyInterop.VirtualKeyFromKey(key) is > 0 and var code)
            Accept($"Key:{code}");
    }

    private void TryAcceptHotkey(Key key)
    {
        // A modifier alone is only the start of a hotkey.
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
            return;
        // Both enumerations use the values of Windows.
        var hotkey = new Hotkey((HotkeyModifiers)Keyboard.Modifiers, KeyInterop.VirtualKeyFromKey(key));
        if (Hotkey.TryParse(hotkey.ToString(), out _))
            Accept(hotkey.ToString());
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        if (_hotkey)
            return;
        // The left button already drags the window.
        string? input = e.ChangedButton switch
        {
            MouseButton.Right => Settings.MouseRight,
            MouseButton.Middle => Settings.MouseMiddle,
            MouseButton.XButton1 => Settings.MouseX1,
            MouseButton.XButton2 => Settings.MouseX2,
            _ => null,
        };
        if (input is not null)
            Accept(input);
    }

    private void Accept(string input)
    {
        Input = input;
        DialogResult = true;
    }
}
