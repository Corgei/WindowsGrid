using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WindowsGrid.App;

/// <summary>Windows settings of the current user that the settings window can change.</summary>
internal static unsafe class SystemOptions
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    private const string RunValue = "WindowsGrid";

    private static string RunCommand => $"\"{AppPaths.Executable}\" --no-splash";

    /// <summary>True when Windows starts this copy of the program at sign-in.</summary>
    public static bool StartWithWindows
    {
        get => string.Equals(Read(RunKey, RunValue) as string, RunCommand, StringComparison.OrdinalIgnoreCase);
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value)
                key.SetValue(RunValue, RunCommand);
            else
                key.DeleteValue(RunValue, throwOnMissingValue: false);
        }
    }

    /// <summary>"Show window contents while dragging".</summary>
    public static bool ShowContentsWhileDragging
    {
        get
        {
            const uint getDragFullWindows = 0x26;
            int on = 1;
            Native.SystemParametersInfoW(getDragFullWindows, 0, &on, 0);
            return on != 0;
        }
        set
        {
            const uint setDragFullWindows = 0x25, saveAndNotify = 0x3;
            if (!Native.SystemParametersInfoW(setDragFullWindows, value ? 1u : 0u, null, saveAndNotify))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>Aero Shake minimizes all other windows when a title bar is shaken.</summary>
    public static bool AeroShakeDisabled
    {
        get => Read(AdvancedKey, "DisallowShaking") is int value && value != 0;
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(AdvancedKey);
            key.SetValue("DisallowShaking", value ? 1 : 0, RegistryValueKind.DWord);
        }
    }

    private static object? Read(string path, string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        return key?.GetValue(name);
    }
}
