namespace ParentalControlCore;

/// <summary>
/// Layer 2: Analyses page content (text/HTML) and URL metadata for explicit material.
/// Uses a weighted keyword scoring approach that produces a confidence value between 0 and 1.
/// </summary>
public class ContentAnalyzer
{
    // Each entry: (keyword, weight).
    // Score = min(1.0, sum_of_matched_weights / NormalisationDivisor).
    // A small number of strong indicators (weight ≥ 0.7) is enough to trigger a block.
    private static readonly (string Keyword, double Weight)[] ExplicitKeywords =
    {
        // Strong indicators – one hit is sufficient to block
        ("pornography",        1.0),
        ("sexually explicit",  1.0),
        ("xxx",                0.9),
        ("hardcore",           0.8),
        ("nude photos",        0.8),
        ("naked photos",       0.8),
        ("adult videos",       0.8),
        ("sex video",          0.8),
        ("sex tape",           0.8),
        ("masturbat",          0.8),
        ("hentai",             0.8),
        ("incest",             0.9),
        ("loli",               0.9),

        // Medium indicators – two or more hits will trigger a block
        ("porn",               0.7),
        ("explicit sex",       0.9),
        ("nude",               0.6),
        ("naked",              0.6),
        ("erotic",             0.6),
        ("nsfw",               0.6),
        ("orgasm",             0.6),
        ("adult content",      0.5),
        ("adult",              0.4),

        // Weaker indicators – contribute to the score but rarely trigger alone
        ("18+",                0.3),
        ("sex",                0.3),
        ("boob",               0.4),
        ("breast",             0.3),
        ("penis",              0.3),
        ("vagina",             0.3),
        ("sex chat",           0.6),
        ("cam girl",           0.6),
        ("cam show",           0.6),
        ("strip tease",        0.6),
    };

    // Denominator for the score formula.
    // A single strong indicator (weight ≈ 0.9–1.0) gives score ≥ 0.6 → above threshold.
    // Two medium indicators combined give score ≥ 0.5.
    private const double NormalisationDivisor = 1.5;

    /// <summary>
    /// Scores the supplied text on a 0–1 scale. A score ≥ <see cref="DefaultThreshold"/>
    /// means the content should be considered explicit.
    /// </summary>
    public const double DefaultThreshold = 0.5;

    public double ScoreText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0.0;

        var lower = text.ToLowerInvariant();
        double total = 0.0;

        foreach (var (keyword, weight) in ExplicitKeywords)
        {
            if (lower.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                total += weight;
        }

        return Math.Clamp(total / NormalisationDivisor, 0.0, 1.0);
    }

    public bool IsExplicit(string text, double threshold = DefaultThreshold) =>
        ScoreText(text) >= threshold;

    /// <summary>
    /// Lightweight URL-path check – scores based on path segments and query strings
    /// without downloading any content.
    /// </summary>
    public double ScoreUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return 0.0;

        // Replace URL-encoding and hyphens so multi-word keywords can match
        var path = (uri.AbsolutePath + " " + uri.Query)
            .Replace('-', ' ')
            .Replace('+', ' ')
            .Replace('%', ' ');

        return ScoreText(path);
    }
}
