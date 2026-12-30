using System.Net;
using System.Text.Json;

namespace WindowsGrid.Core;

public enum UpdateStatus
{
    UpToDate,
    UpdateAvailable,

    /// <summary>GitHub shows no release: none is published, or the repository is private.</summary>
    NoRelease,
    Failed,
}

public sealed record UpdateResult(UpdateStatus Status, Version? Latest = null, Uri? Page = null, string? Error = null);

/// <summary>Looks up the latest GitHub release. It only reports; it never downloads or installs.</summary>
public sealed class UpdateChecker(HttpClient http, string owner, string repository)
{
    public async Task<UpdateResult> CheckAsync(Version current, CancellationToken cancel = default)
    {
        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get, $"https://api.github.com/repos/{owner}/{repository}/releases/latest");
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
            var page = new Uri($"https://github.com/{owner}/{repository}/releases/tag/{Uri.EscapeDataString(tag!)}");
            return latest > Normalize(current)
                ? new UpdateResult(UpdateStatus.UpdateAvailable, latest, page)
                : new UpdateResult(UpdateStatus.UpToDate, latest, page);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException
            or InvalidOperationException || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            return new UpdateResult(UpdateStatus.Failed, Error: e.Message);
        }
    }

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
