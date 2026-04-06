using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using ParentalControl.Core.Models;

namespace ParentalControl.Core.Services
{
    /// <summary>
    /// Records blocked access attempts and generates statistics / exportable reports.
    /// </summary>
    public class BlockingReport
    {
        private readonly string _logPath;
        private readonly string _jsonPath;

        private readonly List<BlockedAttempt> _attempts = new();
        private readonly object _lock = new();

        public BlockingReport()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "ParentalControl"))
        { }

        public BlockingReport(string dataDir)
        {
            Directory.CreateDirectory(dataDir);
            _logPath = Path.Combine(dataDir, "blocked_attempts.log");
            _jsonPath = Path.Combine(dataDir, "blocked_attempts.json");
            LoadHistory();
        }

        // ── Recording ────────────────────────────────────────────────────────

        /// <summary>Records a blocked attempt and persists it.</summary>
        public void Record(string domain, string category, string reason,
            string matchedPattern = "")
        {
            var attempt = new BlockedAttempt
            {
                Timestamp = DateTime.UtcNow,
                Domain = domain,
                Category = category,
                BlockReason = reason,
                MatchedPattern = matchedPattern,
            };

            lock (_lock)
            {
                _attempts.Add(attempt);
                AppendToLog(attempt);
            }
        }

        // ── Queries ──────────────────────────────────────────────────────────

        /// <summary>Returns all recorded blocked attempts, newest first.</summary>
        public IReadOnlyList<BlockedAttempt> GetHistory() =>
            _attempts.OrderByDescending(a => a.Timestamp).ToList();

        /// <summary>Returns blocked attempts within the given time window.</summary>
        public IReadOnlyList<BlockedAttempt> GetHistory(DateTime from, DateTime to) =>
            _attempts
                .Where(a => a.Timestamp >= from && a.Timestamp <= to)
                .OrderByDescending(a => a.Timestamp)
                .ToList();

        /// <summary>Total number of recorded blocked attempts.</summary>
        public int TotalAttempts => _attempts.Count;

        /// <summary>Returns the count of blocked attempts per category.</summary>
        public Dictionary<string, int> GetAttemptsByCategory() =>
            _attempts
                .GroupBy(a => string.IsNullOrWhiteSpace(a.Category) ? "Unknown" : a.Category)
                .ToDictionary(g => g.Key, g => g.Count());

        /// <summary>Returns the top N most frequently blocked domains.</summary>
        public List<(string Domain, int Count)> GetTopBlockedDomains(int top = 10) =>
            _attempts
                .GroupBy(a => a.Domain)
                .OrderByDescending(g => g.Count())
                .Take(top)
                .Select(g => (g.Key, g.Count()))
                .ToList();

        /// <summary>Returns the number of blocks per hour for the last 24 hours.</summary>
        public Dictionary<int, int> GetBlocksPerHourLast24Hours()
        {
            var cutoff = DateTime.UtcNow.AddHours(-24);
            return _attempts
                .Where(a => a.Timestamp >= cutoff)
                .GroupBy(a => a.Timestamp.Hour)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        // ── Export ───────────────────────────────────────────────────────────

        /// <summary>Exports the full history to a plain-text report.</summary>
        public string GenerateTextReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("===================================================");
            sb.AppendLine("     PARENTAL CONTROL – BLOCKED ATTEMPTS REPORT");
            sb.AppendLine($"     Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("===================================================");
            sb.AppendLine();
            sb.AppendLine($"Total blocked attempts : {TotalAttempts}");
            sb.AppendLine();

            sb.AppendLine("── By Category ─────────────────────────────────────");
            foreach (var (cat, count) in GetAttemptsByCategory().OrderByDescending(kv => kv.Value))
                sb.AppendLine($"  {cat,-30} {count,6}");

            sb.AppendLine();
            sb.AppendLine("── Top 20 Blocked Domains ───────────────────────────");
            foreach (var (domain, count) in GetTopBlockedDomains(20))
                sb.AppendLine($"  {domain,-40} {count,6}");

            sb.AppendLine();
            sb.AppendLine("── Recent Activity (last 50 attempts) ───────────────");
            foreach (var a in GetHistory().Take(50))
                sb.AppendLine(
                    $"  {a.Timestamp:yyyy-MM-dd HH:mm:ss}  {a.Domain,-35}  {a.Category,-20}  {a.BlockReason}");

            return sb.ToString();
        }

        /// <summary>Exports the full history to a JSON string.</summary>
        public string GenerateJsonReport()
        {
            var report = new
            {
                GeneratedAt = DateTime.UtcNow,
                TotalAttempts,
                ByCategory = GetAttemptsByCategory(),
                TopDomains = GetTopBlockedDomains(20),
                History = GetHistory(),
            };
            return JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>Saves the JSON history to disk.</summary>
        public void SaveHistory()
        {
            lock (_lock)
            {
                var json = JsonSerializer.Serialize(_attempts,
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_jsonPath, json);
            }
        }

        // ── Internal ─────────────────────────────────────────────────────────

        private void LoadHistory()
        {
            if (!File.Exists(_jsonPath)) return;
            try
            {
                var json = File.ReadAllText(_jsonPath);
                var loaded = JsonSerializer.Deserialize<List<BlockedAttempt>>(json);
                if (loaded != null)
                    _attempts.AddRange(loaded);
            }
            catch { /* ignore corrupt history */ }
        }

        private void AppendToLog(BlockedAttempt attempt)
        {
            try
            {
                var line = $"[{attempt.Timestamp:u}] BLOCKED | {attempt.Category,-20} | " +
                           $"{attempt.Domain,-40} | {attempt.BlockReason}";
                File.AppendAllText(_logPath, line + Environment.NewLine);
            }
            catch { /* log failures must not crash the service */ }
        }
    }
}
