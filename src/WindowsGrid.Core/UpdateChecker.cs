using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WindowsGrid.Core;

public enum UpdateStatus
{
    UpToDate,
    UpdateAvailable,

    /// <summary>GitHub shows no release: none is published, or the repository is private.</summary>
    NoRelease,
    Failed,
}

public sealed record UpdateResult(
    UpdateStatus Status, Version? Latest = null, Uri? Page = null, string? Error = null, UpdateFile? File = null);

/// <summary>The program file of a release.</summary>
/// <param name="Address">Where to download it.</param>
/// <param name="Size">Its size in bytes.</param>
/// <param name="Sha256">The SHA-256 checksum that GitHub calculated, as 64 hexadecimal digits.</param>
public sealed record UpdateFile(Uri Address, long Size, string Sha256);

/// <summary>Looks up the latest GitHub release. It only reports; it never downloads or installs.</summary>
/// <param name="testServer">Replaces GitHub in the end-to-end test.</param>
public sealed partial class UpdateChecker(HttpClient http, string owner, string repository, Uri? testServer = null)
{
    public const string FileName = "WindowsGrid.exe";

    private readonly string _api = testServer?.GetLeftPart(UriPartial.Authority) ?? "https://api.github.com";
    private readonly string _site = testServer?.GetLeftPart(UriPartial.Authority) ?? "https://github.com";

    public async Task<UpdateResult> CheckAsync(Version current, CancellationToken cancel = default)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get, $"{_api}/repos/{owner}/{repository}/releases/latest");
            request.Headers.UserAgent.ParseAdd("WindowsGrid");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await http.SendAsync(request, cancel).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new UpdateResult(UpdateStatus.NoRelease);
            response.EnsureSuccessStatusCode();

            string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
            using var json = JsonDocument.Parse(body);
            string? tag = json.RootElement.GetProperty("tag_name").GetString();
            if (!TryParseTag(tag, out var latest))
                return new UpdateResult(UpdateStatus.Failed, Error: $"The release tag '{tag}' is not a version.");

            // Build the address from known parts, so a response can never send the user elsewhere.
            string releases = $"{_site}/{owner}/{repository}/releases";
            string name = Uri.EscapeDataString(tag!);
            var page = new Uri($"{releases}/tag/{name}");
            return latest > Normalize(current)
                ? new UpdateResult(UpdateStatus.UpdateAvailable, latest, page,
                    File: FindFile(json.RootElement, new Uri($"{releases}/download/{name}/{FileName}")))
                : new UpdateResult(UpdateStatus.UpToDate, latest, page);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException
            or InvalidOperationException or FormatException || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            return new UpdateResult(UpdateStatus.Failed, Error: e.Message);
        }
    }

    /// <returns>Null when the release has no program file with a checksum. The user can then only open the page.</returns>
    private static UpdateFile? FindFile(JsonElement release, Uri address)
    {
        if (!release.TryGetProperty("assets", out var assets))
            return null;
        foreach (var asset in assets.EnumerateArray())
        {
            if (asset.GetProperty("name").GetString() != FileName)
                continue;
            string? digest = asset.TryGetProperty("digest", out var value) ? value.GetString() : null;
            return digest is not null && DigestPattern().IsMatch(digest)
                ? new UpdateFile(address, asset.GetProperty("size").GetInt64(), digest["sha256:".Length..])
                : null;
        }
        return null;
    }

    [GeneratedRegex("^sha256:[0-9a-fA-F]{64}$")]
    private static partial Regex DigestPattern();

    /// <summary>The name of a version as releases use it, for example "v1.2".</summary>
    public static string DisplayName(Version version) =>
        version.Build > 0 ? $"v{version.ToString(3)}" : $"v{version.ToString(2)}";

    /// <summary>Reads tags such as "v1.2" and "1.2.3".</summary>
    public static bool TryParseTag(string? tag, out Version version)
    {
        version = new Version(0, 0, 0, 0);
        string text = (tag ?? "").Trim();
        if (text.StartsWith('v') || text.StartsWith('V'))
            text = text[1..];
        if (!Version.TryParse(text, out var parsed))
            return false;
        version = Normalize(parsed);
        return true;
    }

    // Version treats 1.2 as older than 1.2.0, so fill in the missing parts.
    private static Version Normalize(Version v) =>
        new(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));
}
