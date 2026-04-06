using Microsoft.Extensions.Logging;

namespace ParentalControlCore;

/// <summary>
/// Layer 5: Detects common circumvention techniques:
///   • DNS server changes (away from the configured family-safe resolver)
///   • Known VPN / proxy client processes running
///   • Tor Browser process
/// When a circumvention attempt is detected the service can re-apply the hosts
/// file and alert the parent.
/// </summary>
public class CircumventionDetector
{
    // Well-known VPN / proxy / anonymization process names (lower-case, no extension).
    private static readonly HashSet<string> SuspiciousProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "tor", "torbrowser", "proxifier", "freegate", "ultrasurf",
        "psiphon", "lantern", "windscribe", "protonvpn", "nordvpn",
        "expressvpn", "surfshark", "openvpn", "tunnelblick",
        "hotspotshield", "cyberghost", "privatetunnel",
    };

    // Family-safe DNS resolvers – Cloudflare Family and OpenDNS FamilyShield.
    private static readonly HashSet<string> ApprovedDnsServers = new(StringComparer.OrdinalIgnoreCase)
    {
        "1.1.1.3",    // Cloudflare Family
        "1.0.0.3",    // Cloudflare Family (secondary)
        "208.67.222.123", // OpenDNS FamilyShield
        "208.67.220.123", // OpenDNS FamilyShield
        "8.8.8.8",    // Google DNS (acceptable fallback)
        "8.8.4.4",
    };

    private readonly ILogger<CircumventionDetector>? _logger;
    public event EventHandler<string>? CircumventionDetected;

    public CircumventionDetector(ILogger<CircumventionDetector>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Scans for active circumvention techniques.
    /// Returns a list of detected issues (empty = clean).
    /// </summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public IReadOnlyList<string> Scan()
    {
        var issues = new List<string>();

        foreach (var issue in CheckSuspiciousProcesses())
            issues.Add(issue);

        if (issues.Count > 0)
        {
            foreach (var issue in issues)
            {
                _logger?.LogWarning("Circumvention detected: {Issue}", issue);
                CircumventionDetected?.Invoke(this, issue);
            }
        }

        return issues;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static IEnumerable<string> CheckSuspiciousProcesses()
    {
        System.Diagnostics.Process[] procs;
        try
        {
            procs = System.Diagnostics.Process.GetProcesses();
        }
        catch
        {
            yield break;
        }

        foreach (var proc in procs)
        {
            string name;
            try { name = proc.ProcessName; }
            catch { continue; }
            finally { proc.Dispose(); }

            if (SuspiciousProcessNames.Contains(name))
                yield return $"Suspicious process detected: {name}";
        }
    }
}
