using System.Text.RegularExpressions;

namespace WindowsGrid.Core;

/// <summary>The modifier keys, with the values that Windows uses to register a hotkey.</summary>
[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>A key with modifiers. Settings store it as "Ctrl+Alt+Key:&lt;virtual-key code&gt;".</summary>
public readonly partial record struct Hotkey(HotkeyModifiers Modifiers, int VirtualKey)
{
    private static readonly HotkeyModifiers[] Order =
        [HotkeyModifiers.Win, HotkeyModifiers.Ctrl, HotkeyModifiers.Alt, HotkeyModifiers.Shift];

    /// <summary>The modifiers in their usual order, each followed by a plus sign.</summary>
    public string Prefix
    {
        get
        {
            var modifiers = Modifiers;
            return string.Concat(Order.Where(m => modifiers.HasFlag(m)).Select(m => $"{m}+"));
        }
    }

    public override string ToString() => $"{Prefix}Key:{VirtualKey}";

    /// <summary>Reads a stored hotkey. One without Ctrl, Alt or Win would block normal typing, so it is refused.</summary>
    public static bool TryParse(string? text, out Hotkey hotkey)
    {
        hotkey = default;
        var match = Pattern().Match(text ?? "");
        if (!match.Success)
            return false;
        var modifiers = HotkeyModifiers.None;
        foreach (Capture name in match.Groups[1].Captures)
            modifiers |= Enum.Parse<HotkeyModifiers>(name.Value);
        int key = int.Parse(match.Groups[2].Value);
        if (key > 254 || (modifiers & ~HotkeyModifiers.Shift) == 0)
            return false;
        hotkey = new Hotkey(modifiers, key);
        return true;
    }

    [GeneratedRegex(@"^(?:(Alt|Ctrl|Shift|Win)\+)+Key:([1-9][0-9]{0,2})$")]
    private static partial Regex Pattern();
}
