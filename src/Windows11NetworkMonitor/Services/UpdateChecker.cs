using System.Reflection;
using System.Text.Json;

namespace Windows11NetworkMonitor.Services;

/// <summary>
/// Checks GitHub Releases for a newer version than the running assembly.
/// Unauthenticated single request (startup + manual from the tray menu);
/// no data about the user is sent - the only headers are a User-Agent
/// (required by the API) and nothing else.
/// </summary>
public sealed class UpdateChecker
{
    public const string RepoOwner = "NaveenKumarYeluri";
    public const string RepoName = "windows-11-network-monitor";

    private const int MaxResponseBytes = 256 * 1024;
    private static readonly string ExpectedPathPrefix = $"/{RepoOwner}/{RepoName}/";
    private static readonly HttpClient SharedHttp = CreateHttpClient();

    public static string ReleasesUrl => $"https://github.com/{RepoOwner}/{RepoName}/releases/latest";

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"Windows11NetworkMonitor/{CurrentVersion().ToString(3)}");
        return http;
    }

    public static bool IsTrustedReleaseUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (url.IndexOfAny(['\\', '\r', '\n', '\0']) >= 0) return false;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        return string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            && string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
            && uri.IsDefaultPort
            && string.IsNullOrEmpty(uri.UserInfo)
            && uri.AbsolutePath.StartsWith(ExpectedPathPrefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Tag + URL of a newer release, or null when up-to-date.</summary>
    public sealed record UpdateInfo(string Tag, string Url);

    /// <summary>
    /// Null = up to date (or no network / rate limited) - the caller decides
    /// whether to surface anything.
    /// </summary>
    public static async Task<UpdateInfo?> CheckAsync()
    {
#if DEBUG
        // Don't phone home or nag while testing local builds.
        await Task.CompletedTask;
        return null;
#else
        try
        {
            var current = CurrentVersion();

            using var response = await SharedHttp.GetAsync(
                $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest",
                HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;
            if (response.RequestMessage?.RequestUri is { } finalUri
                && !string.Equals(finalUri.Host, "api.github.com", StringComparison.OrdinalIgnoreCase))
                return null;
            if (response.Content.Headers.ContentLength is > MaxResponseBytes) return null;

            await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var ms = new MemoryStream();
            var buffer = new byte[8192];
            int totalRead = 0;
            int read;
            while ((read = await stream.ReadAsync(buffer).ConfigureAwait(false)) > 0)
            {
                totalRead += read;
                if (totalRead > MaxResponseBytes) return null;
                ms.Write(buffer, 0, read);
            }
            ms.Position = 0;

            using var doc = await JsonDocument.ParseAsync(ms).ConfigureAwait(false);
            var root = doc.RootElement;

            // Drafts and prereleases are not returned by this endpoint; only stable releases.
            var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() : null;
            if (string.IsNullOrWhiteSpace(tag)) return null;

            if (ParseTag(tag) is not { } remote || remote <= current) return null;

            var rawUrl = root.TryGetProperty("html_url", out var u) && u.ValueKind == JsonValueKind.String
                ? u.GetString() : null;
            var safeUrl = IsTrustedReleaseUrl(rawUrl) ? rawUrl! : ReleasesUrl;
            return new UpdateInfo(tag, safeUrl);
        }
        catch
        {
            return null;
        }
#endif
    }

    /// <summary>Accepts "v1.0.2", "V1.0.2", "1.0.2", "1.0.2-beta" → 1.0.2.0.</summary>
    private static Version? ParseTag(string tag)
    {
        var s = tag.Trim();
        if (s.StartsWith('v') || s.StartsWith('V')) s = s[1..];
        var dash = s.IndexOf('-');
        if (dash > 0) s = s[..dash];
        return Version.TryParse(s, out var v) ? v : null;
    }

    /// <summary>Version of the running exe (1.0.1.0 etc. from csproj).</summary>
    public static Version CurrentVersion()
        => Assembly.GetEntryAssembly()?.GetName().Version ?? new Version(0, 0, 0, 0);
}
