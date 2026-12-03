using System.Text.RegularExpressions;

namespace ClipPeek;

public static partial class TikTokLink
{
    [GeneratedRegex(@"/(?:video|photo|v|player/v1|embed/v2|embed)/(\d{10,})")]
    private static partial Regex VideoId();

    public static bool IsTikTok(Uri uri) =>
        uri.Scheme is "https" or "http" &&
        (uri.Host == "tiktok.com" || uri.Host.EndsWith(".tiktok.com"));

    /// <summary>Returns the numeric video id, following short-link redirects by hand.</summary>
    public static async Task<string?> ResolveIdAsync(Uri uri, CancellationToken ct = default)
    {
        // No auto-redirect: the final video page can return 403, and only the Location header is needed.
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(15)
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Linux; Android 14) AppleWebKit/537.36 Chrome/130 Mobile Safari/537.36");

        for (var hop = 0; hop < 6 && IsTikTok(uri); hop++)
        {
            var match = VideoId().Match(uri.AbsolutePath);
            if (match.Success) return match.Groups[1].Value;

            var https = new UriBuilder(uri) { Scheme = "https", Port = -1 }.Uri;
            using var response = await http.GetAsync(https, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.Headers.Location is not { } next) return null;
            uri = new Uri(https, next);
        }
        return null;
    }
}
