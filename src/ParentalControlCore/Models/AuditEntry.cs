namespace ParentalControlCore.Models;

/// <summary>A single entry in the audit / blocking log.</summary>
public class AuditEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string Domain { get; init; } = string.Empty;
    public bool Blocked { get; init; }
    public string Reason { get; init; } = string.Empty;
    public int Layer { get; init; }
    public double ConfidenceScore { get; init; }
    public string? UserName { get; init; }

    public override string ToString() =>
        $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] {(Blocked ? "BLOCKED" : "ALLOWED")} {Domain} | {Reason} (layer={Layer}, conf={ConfidenceScore:P0}) user={UserName}";
}
