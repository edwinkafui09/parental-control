using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ParentalControl.Core.Services
{
    /// <summary>
    /// Analyses URLs and query strings for adult content indicators.
    /// Provides a confidence score and the reason a URL was flagged.
    /// </summary>
    public class ContentAnalyzer
    {
        private readonly BlocklistManager _blocklistManager;
        private readonly List<Regex> _compiledPatterns = new();
        private readonly HashSet<string> _domainSet = new(StringComparer.OrdinalIgnoreCase);

        // Characters commonly used to obfuscate keywords (l33t speak etc.)
        private static readonly Dictionary<char, string> _leet = new()
        {
            ['0'] = "o", ['1'] = "i", ['3'] = "e", ['4'] = "a",
            ['5'] = "s", ['6'] = "g", ['7'] = "t", ['8'] = "b",
            ['@'] = "a", ['$'] = "s", ['+'] = "t",
        };

        public ContentAnalyzer(BlocklistManager blocklistManager)
        {
            _blocklistManager = blocklistManager;
            Reload();
        }

        /// <summary>Reloads domains and patterns from the blocklist manager.</summary>
        public void Reload()
        {
            _compiledPatterns.Clear();
            _domainSet.Clear();

            foreach (var domain in _blocklistManager.LoadBlocklist())
                _domainSet.Add(domain);

            foreach (var pattern in _blocklistManager.LoadPatterns())
            {
                try
                {
                    _compiledPatterns.Add(new Regex(pattern,
                        RegexOptions.IgnoreCase | RegexOptions.Compiled));
                }
                catch (RegexParseException) { /* skip invalid patterns */ }
            }
        }

        /// <summary>
        /// Analyses a URL or domain string.
        /// Returns a <see cref="AnalysisResult"/> with IsBlocked, Confidence (0–100),
        /// Category, and Reason.
        /// </summary>
        public AnalysisResult Analyse(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return AnalysisResult.Clean();

            url = url.Trim().ToLowerInvariant();

            // Strip scheme
            var noScheme = Regex.Replace(url, @"^https?://", string.Empty);
            // Extract host portion
            var host = noScheme.Split('/')[0].Split('?')[0];
            // Remove port
            if (host.Contains(':'))
                host = host.Split(':')[0];
            // Remove www. prefix for matching
            var hostNoWww = host.StartsWith("www.") ? host[4..] : host;

            // 1. Exact domain match (or subdomain match)
            if (_domainSet.Contains(host) || _domainSet.Contains(hostNoWww))
                return AnalysisResult.Blocked(100, "Adult", "Domain is on blocklist", host);

            // 2. Subdomain check: is the parent domain blocked?
            var parts = hostNoWww.Split('.');
            for (int i = 1; i < parts.Length - 1; i++)
            {
                var parent = string.Join('.', parts[i..]);
                if (_domainSet.Contains(parent))
                    return AnalysisResult.Blocked(95, "Adult", $"Subdomain of blocked domain '{parent}'", host);
            }

            // 3. Regex pattern match against full URL
            foreach (var regex in _compiledPatterns)
            {
                if (regex.IsMatch(hostNoWww))
                    return AnalysisResult.Blocked(90, "Adult Pattern",
                        $"URL matches pattern '{regex}'", hostNoWww);
            }

            // 4. Keyword scan (normalised + de-leet)
            var normalised = Normalise(noScheme);
            var (keywordHit, score) = ScanKeywords(normalised);
            if (keywordHit != null)
                return AnalysisResult.Blocked(score, "Keyword",
                    $"Adult keyword detected: '{keywordHit}'", hostNoWww);

            // 5. Obfuscation / bypass attempt detection
            if (ContainsBypassAttempt(noScheme))
                return AnalysisResult.Blocked(70, "Bypass Attempt",
                    "Possible bypass attempt detected", hostNoWww);

            return AnalysisResult.Clean();
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private static string Normalise(string input)
        {
            var sb = new System.Text.StringBuilder(input.Length);
            foreach (char c in input.ToLowerInvariant())
                sb.Append(_leet.TryGetValue(c, out var replacement) ? replacement : c.ToString());
            return sb.ToString();
        }

        private static (string? keyword, int confidence) ScanKeywords(string text)
        {
            foreach (var kw in BlocklistManager.AdultKeywords)
            {
                if (text.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    return (kw, 80);
            }
            return (null, 0);
        }

        private static bool ContainsBypassAttempt(string url)
        {
            // Common bypass indicators: IP addresses, base64 encoded segments, double encoding
            var ipPattern = new Regex(@"\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}");
            if (ipPattern.IsMatch(url)) return false; // IPs alone aren't necessarily bad; skip

            // Base64 blobs in URL paths can hide adult keywords
            var b64segments = Regex.Matches(url, @"[A-Za-z0-9+/]{20,}={0,2}");
            foreach (Match m in b64segments)
            {
                try
                {
                    var decoded = System.Text.Encoding.UTF8.GetString(
                        Convert.FromBase64String(m.Value));
                    var (kw, _) = ScanKeywords(decoded);
                    if (kw != null) return true;
                }
                catch { /* not valid base64 */ }
            }

            // Double URL-encoding
            if (url.Contains("%25") || url.Contains("%2f%2f", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }
    }

    /// <summary>Result returned by <see cref="ContentAnalyzer.Analyse"/>.</summary>
    public class AnalysisResult
    {
        public bool IsBlocked { get; init; }
        /// <summary>Confidence that this URL is adult content (0–100).</summary>
        public int Confidence { get; init; }
        public string Category { get; init; } = string.Empty;
        public string Reason { get; init; } = string.Empty;
        public string MatchedDomain { get; init; } = string.Empty;

        public static AnalysisResult Clean() => new() { IsBlocked = false, Confidence = 0 };

        public static AnalysisResult Blocked(int confidence, string category,
            string reason, string matched) =>
            new()
            {
                IsBlocked = true,
                Confidence = confidence,
                Category = category,
                Reason = reason,
                MatchedDomain = matched,
            };
    }
}
