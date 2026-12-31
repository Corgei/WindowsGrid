using System.Text.Json;
using System.Text.RegularExpressions;

namespace WindowsGrid.Core;

/// <summary>Where a window was, and the scale of its monitor in dots per inch (96 is 100%).</summary>
public sealed record WindowBounds(int Left, int Top, int Width, int Height, int Dpi)
{
    public static WindowBounds From(RectI rect, int dpi) => new(rect.Left, rect.Top, rect.Width, rect.Height, dpi);

    public RectI ToRect() => new(Left, Top, Left + Width, Top + Height);

    /// <summary>
    /// The bounds to use on a monitor: the same size at its scale, moved and if necessary shrunk so
    /// that the window lies inside the work area.
    /// </summary>
    public RectI FitInto(RectI workArea, int dpi)
    {
        // Windows keeps invisible resize borders, which may lie outside.
        int border = Scale(8, dpi, 96);
        int width = Math.Min(Scale(Width, dpi, Dpi), workArea.Width + 2 * border);
        int height = Math.Min(Scale(Height, dpi, Dpi), workArea.Height + border);
        int left = Math.Clamp(Left, workArea.Left - border, workArea.Right + border - width);
        int top = Math.Clamp(Top, workArea.Top, workArea.Bottom + border - height);
        return new RectI(left, top, left + width, top + height);
    }

    private static int Scale(int value, int to, int from) => (int)Math.Round((double)value * to / from);
}

/// <summary>
/// The size and position that each program chose for its window when WindowsGrid first saw it open.
/// Kept in a file, because many programs reopen at the size that the user gave them last.
/// </summary>
public sealed partial class OriginalSizes
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly string _path;
    private readonly Dictionary<string, WindowBounds> _sizes;

    private OriginalSizes(string path, Dictionary<string, WindowBounds> sizes)
    {
        _path = path;
        _sizes = sizes;
    }

    /// <summary>Reads the file. A damaged file counts as empty.</summary>
    public static OriginalSizes Load(string path, out Exception? error)
    {
        error = null;
        var sizes = new Dictionary<string, WindowBounds>();
        try
        {
            if (File.Exists(path))
            {
                var stored = JsonSerializer.Deserialize<Dictionary<string, WindowBounds?>>(File.ReadAllText(path), Json);
                foreach (var (key, bounds) in stored ?? [])
                {
                    if (bounds is { Width: > 0, Height: > 0, Dpi: > 0 })
                        sizes[key] = bounds;
                }
            }
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            error = e;
        }
        return new OriginalSizes(path, sizes);
    }

    public WindowBounds? Find(string key) => _sizes.GetValueOrDefault(key);

    /// <summary>Keeps the bounds only when nothing is known about this kind of window yet.</summary>
    public void RecordFirst(string key, WindowBounds bounds)
    {
        if (_sizes.TryAdd(key, bounds))
            Save();
    }

    /// <summary>Replaces what is known, because the user asked for it.</summary>
    public void Set(string key, WindowBounds bounds)
    {
        _sizes[key] = bounds;
        Save();
    }

    /// <summary>
    /// Names a kind of window: the program and the window class. Parts that change with every
    /// version or run of the program are left out.
    /// </summary>
    /// <param name="program">The path of the program, or the identity of a Store app.</param>
    /// <param name="windowClass">The class of the window.</param>
    public static string KeyFor(string program, string windowClass)
    {
        // These frameworks put run-specific values after the first separator.
        foreach (string framework in (string[])["HwndWrapper", "WindowsForms", "Afx"])
        {
            if (windowClass.StartsWith(framework, StringComparison.Ordinal))
                windowClass = framework;
        }
        return $"{Numbers().Replace(program.ToLowerInvariant(), "#")}|{Numbers().Replace(windowClass, "#")}";
    }

    private void Save() => AtomicFile.WriteAllText(_path, JsonSerializer.Serialize(_sizes, Json));

    [GeneratedRegex("[0-9]+([.][0-9]+)*")]
    private static partial Regex Numbers();
}
