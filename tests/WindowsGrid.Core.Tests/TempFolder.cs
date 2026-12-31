namespace WindowsGrid.Core.Tests;

public sealed class TempFolder : IDisposable
{
    private readonly string _path = Directory.CreateTempSubdirectory("wg-").FullName;

    public string this[string name] => Path.Combine(_path, name);

    public string[] Files => [.. Directory.GetFiles(_path).Select(f => Path.GetFileName(f)!).Order()];

    public void Dispose() => Directory.Delete(_path, recursive: true);
}
