using System.Runtime.InteropServices;
using WindowsGrid.Core;

namespace WindowsGrid.App;

/// <summary>The Win32 calls the app needs.</summary>
internal static unsafe partial class Native
{
    public const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    public const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
    public const int WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202,
        WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205, WM_MBUTTONDOWN = 0x207, WM_MBUTTONUP = 0x208,
        WM_XBUTTONDOWN = 0x20B, WM_XBUTTONUP = 0x20C;
    public const int VK_ESCAPE = 0x1B;

    public const uint EVENT_SYSTEM_MOVESIZESTART = 0x000A, EVENT_SYSTEM_MOVESIZEEND = 0x000B;
    private const uint WINEVENT_OUTOFCONTEXT = 0;

    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10,
        SWP_SHOWWINDOW = 0x40, SWP_NOOWNERZORDER = 0x200, SWP_ASYNCWINDOWPOS = 0x4000;
    public const nint HWND_TOPMOST = -1, HWND_NOTOPMOST = -2;

    private const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
    private const uint WS_THICKFRAME = 0x40000;
    private const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x8000000;
    private const uint GUI_INMOVESIZE = 0x2;
    private const int SW_RESTORE = 9;

    /// <summary>Marks the input this app injects, so its own hook can tell it apart.</summary>
    public const nuint InjectedMarker = 0x57475244;

    public delegate nint HookProc(int code, nint wParam, nint lParam);

    public delegate void WinEventProc(
        nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential)]
    public struct Point { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
        public readonly RectI ToRectI() => new(Left, Top, Right, Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MouseHookData
    {
        public Point Point;
        public uint MouseData, Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KeyHookData
    {
        public uint VirtualKey, ScanCode, Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo
    {
        public uint Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public Rect CaretRect;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint Size;
        public Rect Monitor, Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo
    {
        public uint Size, Flags;
        public nint Cursor;
        public Point Position;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X, Y;
        public uint MouseData, Flags, Time;
        public nuint ExtraInfo;
    }

    // MOUSEINPUT is the largest member of the native union, so it alone gives the right size.
    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public MouseInput Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy { public int State, Flags; public uint Color; public int Animation; }

    [StructLayout(LayoutKind.Sequential)]
    private struct CompositionData { public int Attribute; public nint Data; public nint Size; }

    [DllImport("user32", SetLastError = true)]
    public static extern nint SetWindowsHookExW(int id, HookProc proc, nint module, uint thread);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnhookWindowsHookEx(nint hook);

    [LibraryImport("user32")]
    public static partial nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

    [DllImport("user32")]
    private static extern nint SetWinEventHook(
        uint min, uint max, nint module, WinEventProc proc, uint process, uint thread, uint flags);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnhookWinEvent(nint hook);

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint GetModuleHandleW(string? name);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetGUIThreadInfo(uint thread, GuiThreadInfo* info);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorInfo(CursorInfo* info);

    [LibraryImport("user32")]
    private static partial nint LoadCursorW(nint instance, nint name);

    [LibraryImport("user32")]
    private static partial nint MonitorFromPoint(Point point, uint flags);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfoW(nint monitor, MonitorInfo* info);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint hwnd, Rect* rect);

    [LibraryImport("dwmapi")]
    private static partial int DwmGetWindowAttribute(nint hwnd, uint attribute, void* value, uint size);

    [LibraryImport("user32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool ShowWindowAsync(nint hwnd, int command);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsZoomed(nint hwnd);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindow(nint hwnd);

    [LibraryImport("user32")]
    public static partial uint GetDpiForWindow(nint hwnd);

    [LibraryImport("user32")]
    private static partial int GetWindowLongW(nint hwnd, int index);

    [LibraryImport("user32")]
    private static partial int SetWindowLongW(nint hwnd, int index, int value);

    [LibraryImport("user32")]
    private static partial uint SendInput(uint count, Input* inputs, int size);

    [LibraryImport("user32")]
    private static partial int GetSystemMetrics(int index);

    [LibraryImport("user32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SystemParametersInfoW(uint action, uint param, void* value, uint flags);

    [LibraryImport("user32")]
    private static partial int SetWindowCompositionAttribute(nint hwnd, CompositionData* data);

    public static nint HookWinEvents(uint min, uint max, WinEventProc proc) =>
        SetWinEventHook(min, max, 0, proc, 0, 0, WINEVENT_OUTOFCONTEXT);

    /// <summary>The window the user is dragging right now, or 0.</summary>
    public static nint GetWindowInMoveLoop()
    {
        var info = new GuiThreadInfo { Size = (uint)sizeof(GuiThreadInfo) };
        return GetGUIThreadInfo(0, &info) && (info.Flags & GUI_INMOVESIZE) != 0 ? info.MoveSize : 0;
    }

    /// <summary>
    /// The move loop also runs when a border is dragged. The system then shows a sizing cursor.
    /// </summary>
    public static bool IsSizingCursor()
    {
        var info = new CursorInfo { Size = (uint)sizeof(CursorInfo) };
        if (!GetCursorInfo(&info))
            return false;
        // IDC_SIZENWSE, IDC_SIZENESW, IDC_SIZEWE, IDC_SIZENS
        for (nint id = 32642; id <= 32645; id++)
        {
            if (info.Cursor == LoadCursorW(0, id))
                return true;
        }
        return false;
    }

    public static RectI GetWorkArea(PointI point)
    {
        const uint nearest = 2;
        var info = new MonitorInfo { Size = (uint)sizeof(MonitorInfo) };
        nint monitor = MonitorFromPoint(new Point { X = point.X, Y = point.Y }, nearest);
        return GetMonitorInfoW(monitor, &info) ? info.Work.ToRectI() : new RectI(0, 0, 1, 1);
    }

    public static bool TryGetOuterRect(nint hwnd, out RectI rect)
    {
        Rect native;
        bool ok = GetWindowRect(hwnd, &native);
        rect = ok ? native.ToRectI() : default;
        return ok;
    }

    /// <summary>
    /// The borders of the window that are drawn as nothing. Windows 10 and 11 keep about seven
    /// invisible pixels on the left, right and bottom for the resize handles.
    /// </summary>
    public static Insets GetInvisibleBorders(nint hwnd)
    {
        const uint extendedFrameBounds = 9;
        Rect visible;
        if (!TryGetOuterRect(hwnd, out var outer)
            || DwmGetWindowAttribute(hwnd, extendedFrameBounds, &visible, (uint)sizeof(Rect)) != 0)
            return default;
        var insets = Insets.Between(outer, visible.ToRectI());
        // The two rectangles can be out of step while a window animates.
        return IsPlausible(insets.Left) && IsPlausible(insets.Top) && IsPlausible(insets.Right) && IsPlausible(insets.Bottom)
            ? insets
            : default;

        static bool IsPlausible(int inset) => inset is >= 0 and <= 48;
    }

    public static bool IsResizable(nint hwnd) => ((uint)GetWindowLongW(hwnd, GWL_STYLE) & WS_THICKFRAME) != 0;

    public static void Restore(nint hwnd) => ShowWindowAsync(hwnd, SW_RESTORE);

    public static void MakeClickThrough(nint hwnd) => SetWindowLongW(hwnd, GWL_EXSTYLE,
        GetWindowLongW(hwnd, GWL_EXSTYLE) | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);

    /// <summary>Releases the left button as far as Windows can tell, which ends the move loop.</summary>
    public static void InjectLeftUp()
    {
        const int swapButton = 23;
        const uint leftUp = 0x4, rightUp = 0x10;
        // SendInput takes physical buttons, so a left-handed setup needs the other one.
        var input = new Input
        {
            Mouse = new MouseInput
            {
                Flags = GetSystemMetrics(swapButton) != 0 ? rightUp : leftUp,
                ExtraInfo = InjectedMarker,
            },
        };
        SendInput(1, &input, sizeof(Input));
    }

    /// <summary>Turns blur behind a window on or off. The call is undocumented; failure only loses the blur.</summary>
    public static void SetBlur(nint hwnd, bool on)
    {
        const int accentPolicy = 19, blurBehind = 3;
        try
        {
            var policy = new AccentPolicy { State = on ? blurBehind : 0 };
            var data = new CompositionData { Attribute = accentPolicy, Data = (nint)(&policy), Size = sizeof(AccentPolicy) };
            SetWindowCompositionAttribute(hwnd, &data);
        }
        catch (EntryPointNotFoundException)
        {
        }
    }
}
