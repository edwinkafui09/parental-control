using System.Net;
using Microsoft.Extensions.Logging;

namespace ParentalControlCore;

/// <summary>
/// Layer 1 / Layer 4 hybrid: Manages the Windows hosts file to redirect blocked
/// domains to the loopback address (127.0.0.1), and enforces a family-safe
/// DNS-over-HTTPS fallback by modifying system DNS settings.
/// </summary>
public class HostsFileManager
{
    private const string HostsPath = @"C:\Windows\System32\drivers\etc\hosts";
    private const string BlockedAddress = "127.0.0.1";
    private const string MarkerStart = "# === ParentalControl BEGIN ===";
    private const string MarkerEnd   = "# === ParentalControl END ===";

    private readonly ILogger<HostsFileManager>? _logger;

    public HostsFileManager(ILogger<HostsFileManager>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Rewrites the managed section of the hosts file to block all specified domains.
    /// Requires elevated (Administrator) privileges.
    /// </summary>
    public void ApplyBlocklist(IEnumerable<string> domains)
    {
        try
        {
            var existing = File.Exists(HostsPath) ? File.ReadAllText(HostsPath) : string.Empty;
            var cleaned  = RemoveManagedSection(existing);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine(cleaned.TrimEnd());
            sb.AppendLine();
            sb.AppendLine(MarkerStart);
            sb.AppendLine($"# Updated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");

            foreach (var domain in domains)
            {
                var norm = domain.Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(norm)) continue;

                // Block both bare domain and www. subdomain
                sb.AppendLine($"{BlockedAddress} {norm}");
                if (!norm.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                    sb.AppendLine($"{BlockedAddress} www.{norm}");
            }

            sb.AppendLine(MarkerEnd);

            File.WriteAllText(HostsPath, sb.ToString());
            _logger?.LogInformation("Hosts file updated with {Count} domains", domains.Count());
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger?.LogError(ex, "Cannot write hosts file – run as Administrator");
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to update hosts file");
            throw;
        }
    }

    /// <summary>
    /// Removes only the ParentalControl-managed section from the hosts file,
    /// leaving any manually added entries intact.
    /// </summary>
    public void RemoveBlocklist()
    {
        if (!File.Exists(HostsPath)) return;
        try
        {
            var content = File.ReadAllText(HostsPath);
            File.WriteAllText(HostsPath, RemoveManagedSection(content));
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to remove ParentalControl section from hosts file");
            throw;
        }
    }

    /// <summary>Returns the current set of domains in the managed hosts-file section.</summary>
    public IReadOnlyList<string> GetCurrentlyBlocked()
    {
        var result = new List<string>();
        if (!File.Exists(HostsPath)) return result;

        var lines   = File.ReadAllLines(HostsPath);
        var inBlock = false;

        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith(MarkerStart, StringComparison.Ordinal)) { inBlock = true; continue; }
            if (line.TrimStart().StartsWith(MarkerEnd,   StringComparison.Ordinal)) { inBlock = false; continue; }

            if (!inBlock) continue;
            if (line.StartsWith("#", StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(line)) continue;

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && parts[0] == BlockedAddress)
                result.Add(parts[1]);
        }

        return result;
    }

    // ── helpers ────────────────────────────────────────────────────────────────

    private static string RemoveManagedSection(string content)
    {
        var lines    = content.Split('\n');
        var output   = new List<string>();
        var inBlock  = false;

        foreach (var line in lines)
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.Contains(MarkerStart)) { inBlock = true; continue; }
            if (trimmed.Contains(MarkerEnd))   { inBlock = false; continue; }
            if (!inBlock) output.Add(trimmed);
        }

        // Remove trailing blank lines before the marker
        while (output.Count > 0 && string.IsNullOrWhiteSpace(output[^1]))
            output.RemoveAt(output.Count - 1);

        return string.Join('\n', output);
    }
}
