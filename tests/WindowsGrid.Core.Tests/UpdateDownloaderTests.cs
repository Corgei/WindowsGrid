using System.Net;
using System.Security.Cryptography;
using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class UpdateDownloaderTests
{
    private static readonly byte[] Program = [.. Enumerable.Range(0, 300_000).Select(i => (byte)(i * 7))];
    private static readonly UpdateFile Published =
        new(new Uri("https://example.test/WindowsGrid.exe"), Program.Length, Convert.ToHexString(SHA256.HashData(Program)));

    private sealed class Stub(HttpStatusCode status, Func<Stream> body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StreamContent(body()) });
    }

    /// <summary>A connection that stays open but sends nothing.</summary>
    private sealed class SilentStream : MemoryStream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
        {
            await Task.Delay(Timeout.Infinite, cancel);
            return 0;
        }

        public override bool CanSeek => false;
    }

    private static Task Download(string path, Func<Stream> body, HttpStatusCode status = HttpStatusCode.OK,
        IProgress<double>? progress = null, CancellationToken cancel = default) =>
        new UpdateDownloader(new HttpClient(new Stub(status, body)), TimeSpan.FromMilliseconds(200))
            .DownloadAsync(Published, path, progress, cancel);

    private sealed class LastValue : IProgress<double>
    {
        public double Value { get; private set; }
        public void Report(double value) => Value = value;
    }

    [Fact]
    public async Task Saves_the_published_file()
    {
        using var folder = new TempFolder();
        var progress = new LastValue();
        await Download(folder["new.exe"], () => new MemoryStream(Program), progress: progress);
        Assert.Equal(Program, File.ReadAllBytes(folder["new.exe"]));
        Assert.Equal(1, progress.Value);
    }

    [Fact]
    public async Task Refuses_a_changed_short_or_long_file()
    {
        using var folder = new TempFolder();
        byte[] changed = [.. Program];
        changed[1234] ^= 1;
        foreach (byte[] body in (byte[][])[changed, Program[..^1], [.. Program, 0]])
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => Download(folder["new.exe"], () => new MemoryStream(body)));
            Assert.Empty(folder.Files);
        }
    }

    [Fact]
    public async Task Reports_a_server_error()
    {
        using var folder = new TempFolder();
        await Assert.ThrowsAsync<HttpRequestException>(
            () => Download(folder["new.exe"], () => new MemoryStream(), HttpStatusCode.NotFound));
    }

    [Fact]
    public async Task Gives_up_when_the_data_stops()
    {
        using var folder = new TempFolder();
        await Assert.ThrowsAsync<TimeoutException>(() => Download(folder["new.exe"], () => new SilentStream()));
        Assert.Empty(folder.Files);
    }

    [Fact]
    public async Task Can_be_cancelled()
    {
        using var folder = new TempFolder();
        using var cancel = new CancellationTokenSource(50);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Download(folder["new.exe"], () => new SilentStream(), cancel: cancel.Token));
        Assert.Empty(folder.Files);
    }
}
