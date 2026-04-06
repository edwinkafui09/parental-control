namespace ParentalControlCore.Models;

/// <summary>Holds the outcome of evaluating a URL or domain through the filter layers.</summary>
public class FilterResult
{
    public bool IsBlocked { get; init; }
    public string Domain { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;

    /// <summary>Which detection layer triggered the block (0 = not blocked).</summary>
    public int Layer { get; init; }

    /// <summary>Confidence score 0–1 from the content-analysis layer.</summary>
    public double ConfidenceScore { get; init; }

    public DateTime EvaluatedAt { get; init; } = DateTime.UtcNow;

    public static FilterResult Allowed(string domain) =>
        new() { IsBlocked = false, Domain = domain, Reason = "Allowed" };

    public static FilterResult Blocked(string domain, string reason, int layer, double confidence = 1.0) =>
        new() { IsBlocked = true, Domain = domain, Reason = reason, Layer = layer, ConfidenceScore = confidence };
}
