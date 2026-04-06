using ParentalControlCore.Models;

namespace ParentalControlCore;

/// <summary>
/// Generates summary reports from audit log data.
/// </summary>
public class BlockingReport
{
    private readonly AuditLogger _auditLogger;

    public BlockingReport(AuditLogger auditLogger)
    {
        _auditLogger = auditLogger;
    }

    /// <summary>Returns a formatted summary of recent activity.</summary>
    public string GenerateSummary(int maxEntries = 200)
    {
        var entries = _auditLogger.GetRecentEntries(maxEntries);
        var blocked = entries.Where(e => e.Blocked).ToList();
        var allowed = entries.Where(e => !e.Blocked).ToList();

        var topBlocked = blocked
            .GroupBy(e => e.Domain)
            .OrderByDescending(g => g.Count())
            .Take(10)
            .Select(g => $"  {g.Key} ({g.Count()} attempts)");

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== ParentalControl Blocking Report ===");
        sb.AppendLine($"Report generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine();
        sb.AppendLine($"Total requests evaluated : {entries.Count}");
        sb.AppendLine($"  Blocked                : {blocked.Count}");
        sb.AppendLine($"  Allowed                : {allowed.Count}");
        sb.AppendLine();

        if (blocked.Count > 0)
        {
            sb.AppendLine("Top blocked domains:");
            foreach (var line in topBlocked)
                sb.AppendLine(line);
            sb.AppendLine();

            sb.AppendLine("Blocking by layer:");
            foreach (var group in blocked.GroupBy(e => e.Layer).OrderBy(g => g.Key))
                sb.AppendLine($"  Layer {group.Key}: {group.Count()} blocks");
            sb.AppendLine();
        }

        sb.AppendLine("Recent blocked entries:");
        foreach (var entry in blocked.Take(20))
            sb.AppendLine($"  {entry}");

        return sb.ToString();
    }

    /// <summary>Returns all log entries as a CSV string.</summary>
    public string ExportCsv(int maxEntries = 1000)
    {
        var entries = _auditLogger.GetRecentEntries(maxEntries);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Timestamp,Action,Domain,Reason,Layer,Confidence,User");

        foreach (var e in entries)
        {
            sb.AppendLine(
                $"\"{e.Timestamp:O}\"," +
                $"\"{(e.Blocked ? "BLOCKED" : "ALLOWED")}\"," +
                $"\"{Escape(e.Domain)}\"," +
                $"\"{Escape(e.Reason)}\"," +
                $"{e.Layer}," +
                $"{e.ConfidenceScore:F4}," +
                $"\"{Escape(e.UserName ?? string.Empty)}\"");
        }

        return sb.ToString();
    }

    private static string Escape(string s) => s.Replace("\"", "\"\"");
}
