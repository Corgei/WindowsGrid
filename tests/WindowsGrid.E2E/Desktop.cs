using System.Runtime.InteropServices;
using WindowsGrid.Core;

namespace WindowsGrid.E2E;

/// <summary>Drives the real mouse and keyboard, and measures real windows.</summary>
internal static unsafe class Desktop
{
    public const uint LeftDown = 0x2, LeftUp = 0x4, RightDown = 0x8, RightUp = 0x10, MiddleDown = 0x20, MiddleUp = 0x40;

    [StructLayout(LayoutKind.Sequential)]
    private struct Mouse { public int X, Y; public uint Data, Flags, Time; public nuint Extra; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Keyboard { public ushort Key, Scan; public uint Flags, Time; public nuint Extra; }

    [StructLayout(LayoutKind.Explicit)]
    private struct Payload { [FieldOffset(0)] public Mouse Mouse; [FieldOffset(0)] public Keyboard Keyboard; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input { public uint Type; public Payload Payload; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32", SetLastError = true)]
    private static extern uint SendInput(uint count, Input* inputs, int size);

    [DllImport("dwmapi")]
    private static extern int DwmGetWindowAttribute(nint hwnd, uint attribute, Rect* value, uint size);

    [DllImport("user32", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowW(string? className, string title);

    [DllImport("user32")]
    private static extern nint GetWindow(nint hwnd, uint command);

    [DllImport("user32")]
    private static extern int IsWindowVisible(nint hwnd);

    [DllImport("user32")]
    private static extern int EnumWindows(delegate* unmanaged<nint, nint, int> callback, nint data);

    [DllImport("user32")]
    private static extern uint GetWindowThreadProcessId(nint hwnd, uint* process);

    [DllImport("user32")]
    private static extern int PostMessageW(nint hwnd, uint message, nint wParam, nint lParam);

    /// <summary>
    /// Opens the menu of the notification area icon at the mouse, as a right click on the icon does.
    /// The icon itself can be hidden behind the overflow arrow.
    /// </summary>
    public static void OpenTrayMenu(int process)
    {
        EnumWindows(&Click, process);

        [UnmanagedCallersOnly]
        static int Click(nint hwnd, nint process)
        {
            // Only the hidden window of the icon understands this message of Windows Forms.
            const uint trayMouseMessage = 0x400 + 1024, rightUp = 0x205;
            uint owner;
            GetWindowThreadProcessId(hwnd, &owner);
            if (owner == process)
                PostMessageW(hwnd, trayMouseMessage, 0, (nint)rightUp);
            return 1;
        }
    }

    /// <summary>The visible window with a title, or 0.</summary>
    public static nint FindWindow(string title)
    {
        nint window = FindWindowW(null, title);
        return window != 0 && IsWindowVisible(window) != 0 ? window : 0;
    }

    /// <summary>True when the grid overlay is shown and lies above the given window.</summary>
    public static bool IsOverlayAbove(nint hwnd)
    {
        const uint previous = 3;
        nint overlay = FindWindowW(null, "WindowsGrid overlay");
        if (overlay == 0 || IsWindowVisible(overlay) == 0)
            return false;
        for (nint w = GetWindow(hwnd, previous); w != 0; w = GetWindow(w, previous))
        {
            if (w == overlay)
                return true;
        }
        return false;
    }

    public static void MoveTo(PointI to)
    {
        // Small steps, as a hand would make them.
        var from = Cursor.Position;
        const int steps = 12;
        for (int i = 1; i <= steps; i++)
        {
            Jump(from.X + (to.X - from.X) * i / steps, from.Y + (to.Y - from.Y) * i / steps);
            Thread.Sleep(12);
        }
        Thread.Sleep(60);
    }

    public static void Button(uint flag)
    {
        Send(new Input { Payload = new Payload { Mouse = new Mouse { Flags = flag } } });
        Thread.Sleep(120);
    }

    public static void Key(Keys key, bool down)
    {
        Send(new Input { Type = 1, Payload = new Payload { Keyboard = new Keyboard { Key = (ushort)key, Flags = down ? 0u : 2u } } });
        Thread.Sleep(120);
    }

    public static RectI VisibleBounds(nint hwnd)
    {
        Rect r;
        Marshal.ThrowExceptionForHR(DwmGetWindowAttribute(hwnd, 9, &r, (uint)sizeof(Rect)));
        return new RectI(r.Left, r.Top, r.Right, r.Bottom);
    }

    public static void Screenshot(string path)
    {
        var bounds = SystemInformation.VirtualScreen;
        using var image = new Bitmap(bounds.Width, bounds.Height);
        using (var graphics = Graphics.FromImage(image))
            graphics.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
        image.Save(path);
    }

    private static void Jump(int x, int y)
    {
        var screen = SystemInformation.VirtualScreen;
        const uint moveAbsoluteOnVirtualDesktop = 0x1 | 0x8000 | 0x4000;
        Send(new Input
        {
            Payload = new Payload
            {
                Mouse = new Mouse
                {
                    X = (int)(((x - screen.Left) * 65536L + 32768) / screen.Width),
                    Y = (int)(((y - screen.Top) * 65536L + 32768) / screen.Height),
                    Flags = moveAbsoluteOnVirtualDesktop,
                },
            },
        });
    }

    private static void Send(Input input)
    {
        if (SendInput(1, &input, sizeof(Input)) != 1)
            throw new InvalidOperationException($"Input was refused, error {Marshal.GetLastPInvokeError()}.");
    }
}
