using System.Net;
using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class UpdateCheckerTests
{
    private sealed class Stub(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public Uri? Requested { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            Requested = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static Task<UpdateResult> Check(HttpStatusCode status, string body, string current = "1.2.0.0") =>
        new UpdateChecker(new HttpClient(new Stub(status, body)), "o", "r").CheckAsync(new Version(current));

    [Fact]
    public async Task Asks_the_configured_repository()
    {
        var stub = new Stub(HttpStatusCode.OK, """{"tag_name":"v1.0"}""");
        await new UpdateChecker(new HttpClient(stub), "Corgei", "WindowsGrid").CheckAsync(new Version(1, 0));
        Assert.Equal("https://api.github.com/repos/Corgei/WindowsGrid/releases/latest", stub.Requested!.ToString());
    }

    [Theory]
    [InlineData("v1.3.0", UpdateStatus.UpdateAvailable)]
    [InlineData("v1.10", UpdateStatus.UpdateAvailable)]
    [InlineData("1.2", UpdateStatus.UpToDate)]
    [InlineData("v1.1.9", UpdateStatus.UpToDate)]
    [InlineData("nightly", UpdateStatus.Failed)]
    public async Task Compares_the_release_tag(string tag, UpdateStatus expected) =>
        Assert.Equal(expected, (await Check(HttpStatusCode.OK, $$"""{"tag_name":"{{tag}}"}""")).Status);

    [Theory]
    [InlineData("v1.0", "v1.0")]
    [InlineData("v1.12", "v1.12")]
    [InlineData("v1.2.0", "v1.2")]
    [InlineData("v1.2.3", "v1.2.3")]
    public void Names_versions_like_release_tags(string tag, string expected)
    {
        Assert.True(UpdateChecker.TryParseTag(tag, out var version));
        Assert.Equal(expected, UpdateChecker.DisplayName(version));
    }

    [Fact]
    public async Task Links_to_the_release_page() =>
        Assert.Equal("https://github.com/o/r/releases/tag/v2.0",
            (await Check(HttpStatusCode.OK, """{"tag_name":"v2.0","html_url":"https://evil.example/"}""")).Page!.ToString());

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "", UpdateStatus.NoRelease)]
    [InlineData(HttpStatusCode.Forbidden, "", UpdateStatus.Failed)]
    [InlineData(HttpStatusCode.OK, "<html>", UpdateStatus.Failed)]
    [InlineData(HttpStatusCode.OK, "{}", UpdateStatus.Failed)]
    public async Task Reports_problems_without_throwing(HttpStatusCode status, string body, UpdateStatus expected) =>
        Assert.Equal(expected, (await Check(status, body)).Status);

    [Fact]
    public async Task Finds_the_program_file_and_builds_its_address()
    {
        string digest = new('a', 64);
        var file = (await Check(HttpStatusCode.OK, $$"""
            {"tag_name":"v2.0","assets":[
              {"name":"other.exe","size":1,"digest":"sha256:{{digest}}"},
              {"name":"WindowsGrid.exe","size":7,"digest":"sha256:{{digest}}","browser_download_url":"https://evil.example/"}]}
            """)).File;
        Assert.Equal(new UpdateFile(new Uri("https://github.com/o/r/releases/download/v2.0/WindowsGrid.exe"), 7, digest), file);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("""[{"name":"WindowsGrid.exe","size":7}]""")]
    [InlineData("""[{"name":"WindowsGrid.exe","size":7,"digest":null}]""")]
    [InlineData("""[{"name":"WindowsGrid.exe","size":7,"digest":"sha256:12"}]""")]
    public async Task Offers_only_the_page_when_there_is_no_checksum(string assets)
    {
        var result = await Check(HttpStatusCode.OK, $$"""{"tag_name":"v2.0","assets":{{assets}}}""");
        Assert.Equal(UpdateStatus.UpdateAvailable, result.Status);
        Assert.Null(result.File);
    }
}
