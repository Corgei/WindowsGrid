using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace WindowsGrid.Core;

/// <summary>User settings, stored as JSON.</summary>
public sealed partial class Settings
{
    // Inputs are named "Mouse:Right", "Mouse:Middle", "Mouse:X1", "Mouse:X2", or "Key:<virtual-key code>".
    public const string MouseRight = "Mouse:Right";
    public const string MouseMiddle = "Mouse:Middle";
    public const string MouseX1 = "Mouse:X1";
    public const string MouseX2 = "Mouse:X2";
    public const string KeySpace = "Key:32";
    public const string KeyLeftCtrl = "Key:162";

    public int Columns { get; set; } = 12;
    public int Rows { get; set; } = 6;
    public bool TransposeOnPortrait { get; set; } = true;

    public List<string> ResizeInputs { get; set; } = [MouseRight, KeySpace];
    public List<string> MoveInputs { get; set; } = [MouseMiddle, KeyLeftCtrl];

    /// <summary>Returns the active window to its original size. Empty for none.</summary>
    public string ResetHotkey { get; set; } = "Ctrl+Alt+Key:8";

    /// <summary>Restores the chosen window layout. Empty for none. Only used when a layout is saved.</summary>
    public string LayoutHotkey { get; set; } = "Ctrl+Alt+Key:36";

    public string GridColor { get; set; } = "#FFFFFF";
    public string BackgroundColor { get; set; } = "#101820";
    public string SelectionColor { get; set; } = "#2D9CDB";
    public double OverlayOpacity { get; set; } = 0.6;
    public bool BlurBackground { get; set; }

    /// <summary>
    /// Draws the overlay above the dragged window instead of behind it. On by default, because
    /// a large window would otherwise hide the cells that are being selected.
    /// </summary>
    public bool CoverWindow { get; set; } = true;

    /// <summary>The language of the interface: a code from <see cref="Strings.Languages"/>, or "auto".</summary>
    public string Language { get; set; } = Strings.Automatic;

    public bool ShowSplash { get; set; } = true;
    public bool CheckForUpdates { get; set; } = true;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public Settings Clone() => Parse(ToJson());

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <summary>Reads settings and repairs values that are missing or out of range.</summary>
    /// <exception cref="JsonException">The text is not valid JSON.</exception>
    public static Settings Parse(string json)
    {
        var settings = JsonSerializer.Deserialize<Settings>(json, Json) ?? new Settings();
        settings.Normalize();
        return settings;
    }

    public static Settings Load(string path) => File.Exists(path) ? Parse(File.ReadAllText(path)) : new Settings();

    public void Save(string path) => AtomicFile.WriteAllText(path, ToJson());

    public void Normalize()
    {
        var defaults = new Settings();
        Columns = Math.Clamp(Columns, GridLayout.MinCells, GridLayout.MaxCells);
        Rows = Math.Clamp(Rows, GridLayout.MinCells, GridLayout.MaxCells);
        OverlayOpacity = double.IsFinite(OverlayOpacity) ? Math.Clamp(OverlayOpacity, 0.05, 1) : defaults.OverlayOpacity;
        GridColor = ValidColor(GridColor, defaults.GridColor);
        BackgroundColor = ValidColor(BackgroundColor, defaults.BackgroundColor);
        SelectionColor = ValidColor(SelectionColor, defaults.SelectionColor);

        if (!Strings.Languages.Any(l => l.Code == Language))
            Language = Strings.Automatic;

        if (ResetHotkey != "" && !Hotkey.TryParse(ResetHotkey, out _))
            ResetHotkey = defaults.ResetHotkey;
        if (LayoutHotkey != "" && !Hotkey.TryParse(LayoutHotkey, out _))
            LayoutHotkey = defaults.LayoutHotkey;
        // Only one of them could work.
        if (LayoutHotkey == ResetHotkey)
            LayoutHotkey = "";

        MoveInputs = ValidInputs(MoveInputs);
        // An input can only do one thing. Resize wins.
        ResizeInputs = ValidInputs(ResizeInputs);
        MoveInputs.RemoveAll(ResizeInputs.Contains);
        // Without a resize input the grid cannot be reached.
        if (ResizeInputs.Count == 0)
            ResizeInputs = [.. defaults.ResizeInputs.Except(MoveInputs).DefaultIfEmpty(MouseRight)];
        MoveInputs.RemoveAll(ResizeInputs.Contains);
    }

    public static bool IsValidColor(string? value) => value is not null && ColorPattern().IsMatch(value);

    private static string ValidColor(string? value, string fallback) => IsValidColor(value) ? value! : fallback;

    private static List<string> ValidInputs(List<string>? inputs) =>
        [.. (inputs ?? []).Where(i => i is not null && InputPattern().IsMatch(i)).Distinct()];

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorPattern();

    [GeneratedRegex("^(Mouse:(Right|Middle|X1|X2)|Key:[1-9][0-9]{0,2})$")]
    private static partial Regex InputPattern();
}
