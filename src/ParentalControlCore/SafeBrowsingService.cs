using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace ParentalControlCore;

/// <summary>
/// Layer 3: Queries external Safe Browsing APIs to determine whether a URL is safe.
/// <list type="bullet">
///   <item>Google Safe Browsing v4 (requires API key)</item>
///   <item>Cloudflare DNS-over-HTTPS category lookup (free, no key required)</item>
/// </list>
/// </summary>
public class SafeBrowsingService
{
    private readonly HttpClient _httpClient;
    private readonly string? _googleApiKey;
    private readonly ILogger<SafeBrowsingService>? _logger;

    // Cloudflare blocked-category codes that indicate adult content.
    // Reference: https://developers.cloudflare.com/1.1.1.1/privacy/
    private static readonly HashSet<int> AdultCategories = new() { 7, 8, 9, 10, 11 };

    public SafeBrowsingService(HttpClient httpClient, string? googleApiKey = null,
        ILogger<SafeBrowsingService>? logger = null)
    {
        _httpClient = httpClient;
        _googleApiKey = googleApiKey;
        _logger = logger;
    }

    /// <summary>
    /// Returns true if the URL is flagged as unsafe/adult by any of the integrated APIs.
    /// </summary>
    public async Task<(bool IsUnsafe, string Reason)> CheckUrlAsync(
        string url, CancellationToken ct = default)
    {
        var tasks = new List<Task<(bool, string)>>();

        if (!string.IsNullOrWhiteSpace(_googleApiKey))
            tasks.Add(CheckGoogleSafeBrowsingAsync(url, ct));

        tasks.Add(CheckCloudflareDnsAsync(GetHostFromUrl(url), ct));

        var results = await Task.WhenAll(tasks);

        foreach (var (isUnsafe, reason) in results)
        {
            if (isUnsafe)
                return (true, reason);
        }

        return (false, "Passed all external checks");
    }

    // ── Google Safe Browsing v4 ────────────────────────────────────────────────

    private async Task<(bool IsUnsafe, string Reason)> CheckGoogleSafeBrowsingAsync(
        string url, CancellationToken ct)
    {
        try
        {
            var requestBody = new
            {
                client = new { clientId = "ParentalControl", clientVersion = "1.0" },
                threatInfo = new
                {
                    threatTypes = new[] { "MALWARE", "SOCIAL_ENGINEERING", "UNWANTED_SOFTWARE",
                                          "POTENTIALLY_HARMFUL_APPLICATION" },
                    platformTypes = new[] { "ANY_PLATFORM" },
                    threatEntryTypes = new[] { "URL" },
                    threatEntries = new[] { new { url } }
                }
            };

            var apiUrl = $"https://safebrowsing.googleapis.com/v4/threatMatches:find?key={_googleApiKey}";
            var response = await _httpClient.PostAsJsonAsync(apiUrl, requestBody, ct);

            if (!response.IsSuccessStatusCode)
                return (false, "Google API unavailable");

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("matches", out var matches) &&
                matches.GetArrayLength() > 0)
            {
                return (true, "Google Safe Browsing: threat detected");
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Google Safe Browsing check failed for {Url}", url);
        }

        return (false, "Google Safe Browsing: clean");
    }

    // ── Cloudflare DNS-over-HTTPS ──────────────────────────────────────────────

    private async Task<(bool IsUnsafe, string Reason)> CheckCloudflareDnsAsync(
        string domain, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(domain))
            return (false, "Invalid domain");

        try
        {
            // Use Cloudflare's family-safe DNS resolver; blocked domains return NXDOMAIN.
            var dohUrl = $"https://family.cloudflare-dns.com/dns-query?name={Uri.EscapeDataString(domain)}&type=A";
            using var request = new HttpRequestMessage(HttpMethod.Get, dohUrl);
            request.Headers.Add("Accept", "application/dns-json");

            var response = await _httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return (false, "Cloudflare DoH unavailable");

            var json = await response.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            // status 3 = NXDOMAIN → blocked by Cloudflare Family
            if (doc.RootElement.TryGetProperty("Status", out var status) &&
                status.GetInt32() == 3)
            {
                return (true, "Cloudflare Family DNS: domain blocked");
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Cloudflare DNS check failed for {Domain}", domain);
        }

        return (false, "Cloudflare Family DNS: clean");
    }

    // ── helpers ────────────────────────────────────────────────────────────────

    private static string GetHostFromUrl(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return uri.Host;
        return url;
    }
}
