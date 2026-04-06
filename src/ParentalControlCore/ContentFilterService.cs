using Microsoft.Extensions.Logging;
using ParentalControlCore.Models;

namespace ParentalControlCore;

/// <summary>
/// Central orchestrator that applies all detection layers in order and returns a
/// <see cref="FilterResult"/>. Layers are evaluated cheapest-first; the pipeline
/// short-circuits as soon as a block decision is reached.
///
/// Layers:
///   1 – Static blocklist (hosts-file entries + default domain list)
///   2 – URL / domain keyword pattern analysis
///   3 – External Safe Browsing APIs (Google + Cloudflare)
///   4 – On-page content analysis (text scoring)
/// </summary>
public class ContentFilterService
{
    private readonly BlocklistManager _blocklist;
    private readonly ContentAnalyzer  _analyzer;
    private readonly SafeBrowsingService? _safeBrowsing;
    private readonly AuditLogger      _auditLogger;
    private readonly ILogger<ContentFilterService>? _logger;

    public ContentFilterService(
        BlocklistManager blocklist,
        ContentAnalyzer  analyzer,
        AuditLogger      auditLogger,
        SafeBrowsingService? safeBrowsing = null,
        ILogger<ContentFilterService>? logger = null)
    {
        _blocklist    = blocklist;
        _analyzer     = analyzer;
        _auditLogger  = auditLogger;
        _safeBrowsing = safeBrowsing;
        _logger       = logger;
    }

    /// <summary>
    /// Evaluates a domain against all filter layers and returns the decision.
    /// </summary>
    public async Task<FilterResult> EvaluateDomainAsync(
        string domain, CancellationToken ct = default)
    {
        // Layer 1: Static blocklist
        if (_blocklist.IsBlocked(domain))
        {
            var result = FilterResult.Blocked(domain, "Static blocklist", layer: 1);
            _auditLogger.Log(result);
            return result;
        }

        // Layer 2: Keyword/pattern analysis on the domain itself
        if (_blocklist.MatchesAdultPattern(domain))
        {
            var score  = _analyzer.ScoreText(domain);
            var result = FilterResult.Blocked(domain, "Adult keyword pattern in domain", layer: 2, score);
            _auditLogger.Log(result);
            return result;
        }

        // Layer 3: External APIs
        if (_safeBrowsing is not null)
        {
            var url = $"https://{domain}";
            try
            {
                var (isUnsafe, reason) = await _safeBrowsing.CheckUrlAsync(url, ct);
                if (isUnsafe)
                {
                    var result = FilterResult.Blocked(domain, reason, layer: 3);
                    _auditLogger.Log(result);
                    return result;
                }
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Safe browsing check error for {Domain}", domain);
            }
        }

        var allowed = FilterResult.Allowed(domain);
        _auditLogger.Log(allowed);
        return allowed;
    }

    /// <summary>
    /// Evaluates a full URL, including path-level content scoring and optional
    /// on-page text analysis.
    /// </summary>
    public async Task<FilterResult> EvaluateUrlAsync(
        string url,
        string? pageContent = null,
        CancellationToken ct = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return FilterResult.Allowed(url);

        // First evaluate the domain
        var domainResult = await EvaluateDomainAsync(uri.Host, ct);
        if (domainResult.IsBlocked) return domainResult;

        // Layer 2 extended: URL path scoring
        var urlScore = _analyzer.ScoreUrl(url);
        if (urlScore >= ContentAnalyzer.DefaultThreshold)
        {
            var result = FilterResult.Blocked(uri.Host,
                "Adult content detected in URL path", layer: 2, urlScore);
            _auditLogger.Log(result);
            return result;
        }

        // Layer 4: On-page content analysis (when content is available)
        if (!string.IsNullOrWhiteSpace(pageContent))
        {
            var contentScore = _analyzer.ScoreText(pageContent);
            if (contentScore >= ContentAnalyzer.DefaultThreshold)
            {
                var result = FilterResult.Blocked(uri.Host,
                    "Adult content detected on page", layer: 4, contentScore);
                _auditLogger.Log(result);
                return result;
            }
        }

        return FilterResult.Allowed(uri.Host);
    }
}
