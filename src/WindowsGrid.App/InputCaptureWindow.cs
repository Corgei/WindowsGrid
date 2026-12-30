using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>Waits for one key or mouse button.</summary>
internal sealed class InputCaptureWindow : Window
{
    public InputCaptureWindow()
    {
        Title = "Add input";
        Width = 340;
        Height = 130;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = new TextBlock
        {
            Text = "Press a key or a mouse button here.\nEsc cancels.",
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
        else if (KeyInterop.VirtualKeyFromKey(key) is > 0 and var code)
            Accept($"Key:{code}");
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        // The left button already drags the window.
        string? input = e.ChangedButton switch
        {
            MouseButton.Right => Settings.MouseRight,
            MouseButton.Middle => Settings.MouseMiddle,
            MouseButton.XButton1 => "Mouse:X1",
            MouseButton.XButton2 => "Mouse:X2",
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
