using System.Text.Json;
using System.Text.Json.Serialization;

namespace WindowsGrid.Core;

/// <summary>The saved layouts, kept in a file.</summary>
public sealed class LayoutStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private sealed record Content(string? Default, IReadOnlyList<WindowLayout?>? Layouts);

    private readonly string _path;
    private readonly Func<string, string?> _protect;
    private List<WindowLayout> _layouts = [];
    private string? _default;

    private LayoutStore(string path, Func<string, string?> protect)
    {
        _path = path;
        _protect = protect;
    }

    /// <summary>The layouts in alphabetical order.</summary>
    public IReadOnlyList<WindowLayout> Layouts => _layouts;

    /// <summary>The layout that the hotkey restores, or null when there is none.</summary>
    public WindowLayout? Default => Find(_default) ?? _layouts.FirstOrDefault();

    /// <summary>Reads the file. A damaged one is kept beside it as ".damaged", and no layouts are loaded.</summary>
    /// <param name="protect">Encrypts a window title for the file, or returns null to leave it out.</param>
    /// <param name="unprotect">Reverses <paramref name="protect"/>, or returns null when it cannot.</param>
    public static LayoutStore Load(
        string path, Func<string, string?> protect, Func<string, string?> unprotect, out Exception? error)
    {
        error = null;
        var store = new LayoutStore(path, protect);
        try
        {
            if (File.Exists(path) && JsonSerializer.Deserialize<Content>(File.ReadAllText(path), Json) is { } content)
            {
                foreach (var layout in content.Layouts ?? [])
                {
                    if (IsValid(layout) && store.Find(layout!.Name) is null)
                        store._layouts.Add(ConvertTitles(layout, unprotect));
                }
                store._default = content.Default;
                store.Sort();
            }
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            error = e;
            store._layouts.Clear();
            KeepDamaged(path);
        }
        return store;
    }

    public WindowLayout? Find(string? name) =>
        _layouts.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Adds a layout, or replaces the one with the same name.</summary>
    /// <exception cref="IOException">The file cannot be written. Nothing changes.</exception>
    /// <exception cref="UnauthorizedAccessException">The file cannot be written. Nothing changes.</exception>
    public void Set(WindowLayout layout)
    {
        var old = Find(layout.Name);
        Change([.. _layouts.Where(l => l != old), layout.WithNeededTitles()],
            old is not null && old == Default ? layout.Name : _default);
    }

    /// <inheritdoc cref="Set"/>
    public void Remove(string name)
    {
        var old = Find(name);
        Change([.. _layouts.Where(l => l != old)], _default);
    }

    /// <summary>Chooses the layout for the hotkey.</summary>
    /// <inheritdoc cref="Set"/>
    public void SetDefault(string name) => Change([.. _layouts], name);

    /// <summary>A name that is still free, such as "Layout 2".</summary>
    /// <param name="format">The name with a placeholder for the number.</param>
    public string FreeName(string format) =>
        Enumerable.Range(1, _layouts.Count + 1).Select(n => string.Format(format, n)).First(n => Find(n) is null);

    private void Change(List<WindowLayout> layouts, string? defaultName)
    {
        // The first layout keeps the hotkey when others are added.
        defaultName ??= layouts.FirstOrDefault()?.Name;
        var content = new Content(defaultName, [.. layouts.Select(l => ConvertTitles(l, _protect))]);
        AtomicFile.WriteAllText(_path, JsonSerializer.Serialize(content, Json));
        _layouts = layouts;
        _default = defaultName;
        Sort();
    }

    private void Sort() => _layouts.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

    private static WindowLayout ConvertTitles(WindowLayout layout, Func<string, string?> convert) => layout with
    {
        Windows = [.. layout.Windows.Select(w => w.Title is null ? w : w with { Title = convert(w.Title) })],
    };

    private static bool IsValid(WindowLayout? layout) =>
        layout is { Monitors: not null, Windows: not null } && !string.IsNullOrWhiteSpace(layout.Name)
        && layout.Monitors.All(m => m is { Id: not null, Model: not null })
        && layout.Windows.All(w => w is { Kind: not null, Name: not null, Bounds: not null }
            && w.Monitor >= 0 && w.Monitor < layout.Monitors.Count
            && IsReasonable(w.Bounds.Left) && IsReasonable(w.Bounds.Top)
            && IsReasonable(w.Bounds.Right) && IsReasonable(w.Bounds.Bottom)
            && w.Bounds.Right > w.Bounds.Left && w.Bounds.Bottom > w.Bounds.Top);

    // A window can reach over the edge of its monitor, but not by this much.
    private static bool IsReasonable(double part) => Math.Abs(part) <= 20;

    private static void KeepDamaged(string path)
    {
        try
        {
            File.Copy(path, path + ".damaged", overwrite: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Then the file itself is still there, until the user saves a new layout.
        }
    }
}
