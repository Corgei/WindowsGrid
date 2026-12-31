using System.Windows.Input;
using System.Windows.Interop;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>One system-wide hotkey.</summary>
internal sealed class HotkeyListener : IDisposable
{
    private const int Id = 1;
    private const nint MessageOnly = -3;
    private readonly HwndSource _source = new(new HwndSourceParameters("WindowsGrid hotkey") { ParentWindow = MessageOnly });

    public HotkeyListener() => _source.AddHook(OnMessage);

    public event Action? Pressed;

    /// <returns>False when another program already uses the hotkey.</returns>
    public bool Listen(Hotkey hotkey)
    {
        Stop();
        return Native.RegisterHotKey(
            _source.Handle, Id, (uint)hotkey.Modifiers | Native.MOD_NOREPEAT, (uint)hotkey.VirtualKey);
    }

    public void Stop() => Native.UnregisterHotKey(_source.Handle, Id);

    public void Dispose()
    {
        Stop();
        _source.Dispose();
    }

    public static string DisplayName(Hotkey hotkey) => hotkey.Prefix + KeyInterop.KeyFromVirtualKey(hotkey.VirtualKey) switch
    {
        Key.Back => "Backspace",
        Key.Return => "Enter",
        >= Key.D0 and <= Key.D9 and var digit => (digit - Key.D0).ToString(),
        var key => key.ToString(),
    };

    private nint OnMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == Native.WM_HOTKEY)
        {
            handled = true;
            Pressed?.Invoke();
        }
        return 0;
    }
}
