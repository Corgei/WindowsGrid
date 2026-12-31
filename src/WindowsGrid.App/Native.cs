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
    public const uint EVENT_OBJECT_SHOW = 0x8002;
    private const uint WINEVENT_OUTOFCONTEXT = 0, WINEVENT_SKIPOWNPROCESS = 2;
    public const int WM_HOTKEY = 0x312;
    public const uint MOD_NOREPEAT = 0x4000;
    public const int ERROR_ACCESS_DENIED = 5;

    public const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOZORDER = 0x4, SWP_NOACTIVATE = 0x10,
        SWP_SHOWWINDOW = 0x40, SWP_NOOWNERZORDER = 0x200, SWP_ASYNCWINDOWPOS = 0x4000;
    public const nint HWND_TOPMOST = -1, HWND_NOTOPMOST = -2;

    private const int GWL_STYLE = -16, GWL_EXSTYLE = -20;
    private const uint WS_THICKFRAME = 0x40000;
    private const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x8000000;
    private const uint GUI_INMOVESIZE = 0x2;
    private const int SW_SHOWMAXIMIZED = 3, SW_SHOWNOACTIVATE = 4, SW_SHOWMINNOACTIVE = 7, SW_RESTORE = 9;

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
    private struct MonitorInfoEx
    {
        public MonitorInfo Info;
        public fixed char Device[32];
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DisplayDevice
    {
        public uint Size;
        public fixed char Name[32];
        public fixed char Description[128];
        public uint Flags;
        public fixed char Id[128];
        public fixed char Key[128];
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPlacement
    {
        public uint Length, Flags, ShowCommand;
        public Point Minimized, Maximized;
        public Rect Normal;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey { public Guid Format; public uint Id; }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant { public ushort Type; private readonly ushort _1, _2, _3; public nint Value; private readonly nint _4; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out uint count);
        void GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(in PropertyKey key, out PropVariant value);
        void SetValue(in PropertyKey key, in PropVariant value);
        void Commit();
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
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsIconic(nint hwnd);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint hwnd);

    // Not in every version of Windows 10.
    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowArranged(nint hwnd);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowPlacement(nint hwnd, WindowPlacement* placement);

    [LibraryImport("user32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPlacement(nint hwnd, WindowPlacement* placement);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumDisplayMonitors(
        nint context, Rect* clip, delegate* unmanaged<nint, nint, Rect*, nint, int> callback, nint data);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumDisplayDevicesW(char* device, uint index, DisplayDevice* result, uint flags);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetProcessTimes(nint process, long* created, long* exited, long* kernel, long* user);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool SetForegroundWindow(nint hwnd);

    [LibraryImport("user32")]
    private static partial nint MonitorFromWindow(nint hwnd, uint flags);

    [LibraryImport("shcore")]
    private static partial int GetDpiForMonitor(nint monitor, int type, uint* x, uint* y);

    [LibraryImport("user32")]
    public static partial nint GetForegroundWindow();

    [LibraryImport("user32")]
    private static partial nint GetAncestor(nint hwnd, uint flags);

    [LibraryImport("user32")]
    private static partial nint GetWindow(nint hwnd, uint command);

    [LibraryImport("user32")]
    private static partial uint GetWindowThreadProcessId(nint hwnd, uint* process);

    [LibraryImport("user32")]
    private static partial int GetWindowTextW(nint hwnd, char* text, int size);

    [LibraryImport("user32")]
    private static partial int GetClassNameW(nint hwnd, char* text, int size);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumWindows(delegate* unmanaged<nint, nint, int> callback, nint data);

    [LibraryImport("kernel32")]
    private static partial nint OpenProcess(uint access, int inherit, uint process);

    [LibraryImport("kernel32")]
    private static partial int CloseHandle(nint handle);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryFullProcessImageNameW(nint process, uint flags, char* name, uint* size);

    [DllImport("shell32")]
    private static extern int SHGetPropertyStoreForWindow(nint hwnd, in Guid id, out IPropertyStore? store);

    [DllImport("ole32")]
    private static extern int PropVariantClear(ref PropVariant value);

    [LibraryImport("user32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnregisterHotKey(nint hwnd, int id);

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

    /// <summary>Watches the windows of other programs only.</summary>
    public static nint HookOtherWindows(uint min, uint max, WinEventProc proc) =>
        SetWinEventHook(min, max, 0, proc, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);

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

    /// <summary>All top-level windows, hidden ones included, from front to back.</summary>
    public static List<nint> GetTopLevelWindows()
    {
        var windows = new List<nint>();
        var handle = GCHandle.Alloc(windows);
        try
        {
            EnumWindows(&Add, GCHandle.ToIntPtr(handle));
        }
        finally
        {
            handle.Free();
        }
        return windows;

        [UnmanagedCallersOnly]
        static int Add(nint hwnd, nint data)
        {
            ((List<nint>)GCHandle.FromIntPtr(data).Target!).Add(hwnd);
            return 1;
        }
    }

    public static bool IsTopLevel(nint hwnd)
    {
        const uint root = 2;
        return GetAncestor(hwnd, root) == hwnd;
    }

    /// <summary>
    /// True for the main window of a program that the user can see and resize. Dialogs, menus,
    /// tool windows and the windows of this program do not count.
    /// </summary>
    public static bool IsProgramWindow(nint hwnd)
    {
        const uint owner = 4;
        return IsWindowVisible(hwnd) && IsTopLevel(hwnd) && GetWindow(hwnd, owner) == 0 && IsResizable(hwnd)
            && (GetWindowLongW(hwnd, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) == 0
            && !IsCloaked(hwnd) && GetProcessId(hwnd) != Environment.ProcessId && GetTitle(hwnd) != "";
    }

    /// <summary>
    /// A cloaked window counts as visible but is not on the screen. Windows does this to windows
    /// on other virtual desktops and to Store apps that are still starting or suspended.
    /// </summary>
    public static bool IsCloaked(nint hwnd)
    {
        const uint cloaked = 14;
        int value;
        return DwmGetWindowAttribute(hwnd, cloaked, &value, sizeof(int)) == 0 && value != 0;
    }

    public static string GetTitle(nint hwnd)
    {
        const int size = 256;
        char* text = stackalloc char[size];
        return new string(text, 0, GetWindowTextW(hwnd, text, size));
    }

    public static string GetClass(nint hwnd)
    {
        const int size = 257;
        char* text = stackalloc char[size];
        return new string(text, 0, GetClassNameW(hwnd, text, size));
    }

    /// <summary>The path of the program that owns a window, or the identity of a Store app.</summary>
    public static string? GetProgram(nint hwnd)
    {
        const uint queryLimitedInformation = 0x1000;
        nint process = OpenProcess(queryLimitedInformation, 0, GetProcessId(hwnd));
        if (process == 0)
            return null;
        string path;
        try
        {
            uint size = 1024;
            char* text = stackalloc char[(int)size];
            if (!QueryFullProcessImageNameW(process, 0, text, &size))
                return null;
            path = new string(text, 0, (int)size);
        }
        finally
        {
            CloseHandle(process);
        }
        // One process owns the frames of all Store apps.
        return path.EndsWith(@"\ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase) ? GetAppId(hwnd) : path;
    }

    /// <summary>The identity that a program gave to a window, or null.</summary>
    public static string? GetAppId(nint hwnd)
    {
        const ushort unicodeString = 31;
        var appUserModelId = new PropertyKey { Format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 };
        if (SHGetPropertyStoreForWindow(hwnd, typeof(IPropertyStore).GUID, out var store) != 0 || store is null)
            return null;
        try
        {
            if (store.GetValue(appUserModelId, out var value) != 0)
                return null;
            string? id = value.Type == unicodeString ? Marshal.PtrToStringUni(value.Value) : null;
            PropVariantClear(ref value);
            return id;
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    private static uint GetProcessId(nint hwnd)
    {
        uint process;
        GetWindowThreadProcessId(hwnd, &process);
        return process;
    }

    /// <summary>True when Windows Snap put the window where it is.</summary>
    public static bool IsArranged(nint hwnd)
    {
        try
        {
            return IsWindowArranged(hwnd);
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// The bounds of a window, or for one that is maximized, minimized or snapped, the bounds that
    /// it had before.
    /// </summary>
    public static bool TryGetNormalRect(nint hwnd, out RectI rect)
    {
        if (!IsZoomed(hwnd) && !IsIconic(hwnd) && !IsArranged(hwnd))
            return TryGetOuterRect(hwnd, out rect);

        rect = default;
        const uint nearest = 2;
        var placement = new WindowPlacement { Length = (uint)sizeof(WindowPlacement) };
        var info = new MonitorInfo { Size = (uint)sizeof(MonitorInfo) };
        if (!GetWindowPlacement(hwnd, &placement) || !GetMonitorInfoW(MonitorFromWindow(hwnd, nearest), &info))
            return false;
        // These coordinates start at the work area, not at the edge of the monitor.
        int x = info.Work.Left - info.Monitor.Left, y = info.Work.Top - info.Monitor.Top;
        var normal = placement.Normal.ToRectI();
        rect = new RectI(normal.Left + x, normal.Top + y, normal.Right + x, normal.Bottom + y);
        return rect is { Width: > 0, Height: > 0 };
    }

    /// <summary>The scale of the monitor at a point, in dots per inch.</summary>
    public static int GetDpiAt(PointI point)
    {
        const uint nearest = 2;
        uint x, y;
        nint monitor = MonitorFromPoint(new Point { X = point.X, Y = point.Y }, nearest);
        return GetDpiForMonitor(monitor, 0, &x, &y) == 0 ? (int)x : 96;
    }

    /// <summary>The monitor that a window is on, or the nearest one.</summary>
    public static nint GetMonitor(nint hwnd)
    {
        const uint nearest = 2;
        return MonitorFromWindow(hwnd, nearest);
    }

    /// <summary>All connected monitors.</summary>
    public static List<(nint Handle, LayoutMonitor Monitor)> GetMonitors()
    {
        var handles = new List<nint>();
        var list = GCHandle.Alloc(handles);
        try
        {
            EnumDisplayMonitors(0, null, &Add, GCHandle.ToIntPtr(list));
        }
        finally
        {
            list.Free();
        }

        var monitors = new List<(nint, LayoutMonitor)>();
        foreach (nint handle in handles)
        {
            var info = new MonitorInfoEx { Info = new MonitorInfo { Size = (uint)sizeof(MonitorInfoEx) } };
            if (!GetMonitorInfoW(handle, (MonitorInfo*)&info))
                continue;
            string id = GetMonitorId(info.Device);
            var work = info.Info.Work;
            monitors.Add((handle, new LayoutMonitor(id, GetMonitorModel(id), work.Left, work.Top, work.Right, work.Bottom)));
        }
        return monitors;

        [UnmanagedCallersOnly]
        static int Add(nint monitor, nint context, Rect* bounds, nint data)
        {
            ((List<nint>)GCHandle.FromIntPtr(data).Target!).Add(monitor);
            return 1;
        }
    }

    /// <returns>For example "\\?\DISPLAY#DEL40A9#5&amp;1a2b&amp;0&amp;UID256#{...}", or an empty string.</returns>
    private static string GetMonitorId(char* device)
    {
        const uint interfaceName = 1, active = 1;
        for (uint i = 0; ; i++)
        {
            var display = new DisplayDevice { Size = (uint)sizeof(DisplayDevice) };
            if (!EnumDisplayDevicesW(device, i, &display, interfaceName))
                return "";
            if ((display.Flags & active) != 0)
                return new string(display.Id);
        }
    }

    /// <summary>The model from the identity of a monitor, with the serial number that the monitor reports.</summary>
    private static string GetMonitorModel(string id)
    {
        string[] parts = id.Split('#');
        if (parts.Length < 3)
            return "";
        const int serial = 12;
        using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
            $@"SYSTEM\CurrentControlSet\Enum\DISPLAY\{parts[1]}\{parts[2]}\Device Parameters");
        return key?.GetValue("EDID") is byte[] { Length: >= 128 } edid
            ? $"{parts[1]}:{BitConverter.ToUInt32(edid, serial):X8}"
            : parts[1];
    }

    /// <summary>Names a window until it closes. Windows can give its handle to another one later.</summary>
    public static string? GetInstance(nint hwnd)
    {
        const uint queryLimitedInformation = 0x1000;
        uint id = GetProcessId(hwnd);
        nint process = OpenProcess(queryLimitedInformation, 0, id);
        if (process == 0)
            return null;
        try
        {
            long created, exited, kernel, user;
            return GetProcessTimes(process, &created, &exited, &kernel, &user) ? $"{hwnd:x}.{id:x}.{created:x}" : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    /// <summary>Minimizes a window that returns to the given bounds later.</summary>
    /// <returns>False when Windows does not allow it.</returns>
    public static bool Minimize(nint hwnd, RectI bounds)
    {
        const uint async = 4, nearest = 2;
        var middle = new Point { X = (bounds.Left + bounds.Right) / 2, Y = (bounds.Top + bounds.Bottom) / 2 };
        var info = new MonitorInfo { Size = (uint)sizeof(MonitorInfo) };
        var placement = new WindowPlacement { Length = (uint)sizeof(WindowPlacement) };
        if (!GetWindowPlacement(hwnd, &placement) || !GetMonitorInfoW(MonitorFromPoint(middle, nearest), &info))
            return false;
        // These coordinates start at the work area, not at the edge of the monitor.
        int x = info.Work.Left - info.Monitor.Left, y = info.Work.Top - info.Monitor.Top;
        placement.Normal = new Rect
        {
            Left = bounds.Left - x, Top = bounds.Top - y, Right = bounds.Right - x, Bottom = bounds.Bottom - y,
        };
        placement.ShowCommand = SW_SHOWMINNOACTIVE;
        placement.Flags |= async;
        return SetWindowPlacement(hwnd, &placement);
    }

    public static void Maximize(nint hwnd) => ShowWindowAsync(hwnd, SW_SHOWMAXIMIZED);

    /// <summary>Ends the minimized or maximized state without activating the window.</summary>
    public static void RestoreInBackground(nint hwnd) => ShowWindowAsync(hwnd, SW_SHOWNOACTIVATE);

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
