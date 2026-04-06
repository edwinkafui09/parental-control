using System.Text;
using Microsoft.Extensions.Logging;
using ParentalControlCore.Models;

namespace ParentalControlCore;

/// <summary>
/// Layer 6: Records all filter events to:
///   1. A rolling log file under ProgramData\ParentalControl\
///   2. The Windows Application event log (when running on Windows with admin rights)
/// </summary>
public class AuditLogger
{
    private const string EventSource  = "ParentalControl";
    private const string EventLogName = "Application";

    private readonly string _logDirectory;
    private readonly ILogger<AuditLogger>? _logger;
    private readonly bool _useEventLog;
    private readonly object _fileLock = new();

    public AuditLogger(string? logDirectory = null, bool useEventLog = false,
        ILogger<AuditLogger>? logger = null)
    {
        _logDirectory = logDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ParentalControl", "logs");
        _useEventLog  = useEventLog && OperatingSystem.IsWindows();
        _logger       = logger;

        Directory.CreateDirectory(_logDirectory);
    }

    public void Log(AuditEntry entry)
    {
        WriteToFile(entry);

        if (_useEventLog)
            WriteToEventLog(entry);

        _logger?.LogInformation(entry.ToString());
    }

    public void Log(FilterResult result, string? userName = null)
    {
        Log(new AuditEntry
        {
            Domain          = result.Domain,
            Blocked         = result.IsBlocked,
            Reason          = result.Reason,
            Layer           = result.Layer,
            ConfidenceScore = result.ConfidenceScore,
            UserName        = userName,
        });
    }

    /// <summary>Returns the most recent log entries, newest first.</summary>
    public IReadOnlyList<AuditEntry> GetRecentEntries(int maxCount = 200)
    {
        var logFile = CurrentLogFilePath();
        var entries = new List<AuditEntry>();

        if (!File.Exists(logFile)) return entries;

        try
        {
            var lines = File.ReadAllLines(logFile);
            foreach (var line in lines.Reverse().Take(maxCount))
            {
                var e = ParseLine(line);
                if (e is not null) entries.Add(e);
            }
        }
        catch { /* best-effort */ }

        return entries;
    }

    // ── internals ──────────────────────────────────────────────────────────────

    private string CurrentLogFilePath() =>
        Path.Combine(_logDirectory, $"parental-control-{DateTime.UtcNow:yyyy-MM-dd}.log");

    private void WriteToFile(AuditEntry entry)
    {
        try
        {
            var line = $"{entry.Timestamp:O}|{(entry.Blocked ? "BLOCKED" : "ALLOWED")}|{entry.Domain}|{entry.Reason}|{entry.Layer}|{entry.ConfidenceScore:F4}|{entry.UserName ?? string.Empty}";
            lock (_fileLock)
                File.AppendAllText(CurrentLogFilePath(), line + Environment.NewLine);
        }
        catch { /* best-effort */ }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private void WriteToEventLog(AuditEntry entry)
    {
        try
        {
            if (!System.Diagnostics.EventLog.SourceExists(EventSource))
                System.Diagnostics.EventLog.CreateEventSource(EventSource, EventLogName);

            using var log = new System.Diagnostics.EventLog(EventLogName) { Source = EventSource };
            var message = entry.ToString();
            var type = entry.Blocked
                ? System.Diagnostics.EventLogEntryType.Warning
                : System.Diagnostics.EventLogEntryType.Information;

            log.WriteEntry(message, type, entry.Blocked ? 1001 : 1000);
        }
        catch { /* best-effort – not all environments support event log */ }
    }

    private static AuditEntry? ParseLine(string line)
    {
        var parts = line.Split('|');
        if (parts.Length < 6) return null;

        try
        {
            return new AuditEntry
            {
                Timestamp       = DateTime.Parse(parts[0]),
                Blocked         = parts[1] == "BLOCKED",
                Domain          = parts[2],
                Reason          = parts[3],
                Layer           = int.TryParse(parts[4], out var l) ? l : 0,
                ConfidenceScore = double.TryParse(parts[5], out var c) ? c : 0,
                UserName        = parts.Length > 6 ? parts[6] : null,
            };
        }
        catch { return null; }
    }
}
