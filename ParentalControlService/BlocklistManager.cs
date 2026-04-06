namespace ParentalControlService;

/// <summary>
/// Loads and manages the adult content domain blocklist.
/// </summary>
public class BlocklistManager
{
    private readonly ILogger<BlocklistManager> _logger;
    private readonly string _blocklistPath;
    private List<string> _blockedDomains = new();

    public BlocklistManager(ILogger<BlocklistManager> logger)
    {
        _logger = logger;

        // Look for blocklist relative to the executable location
        string exeDir = AppContext.BaseDirectory;
        _blocklistPath = Path.Combine(exeDir, "data", "blocklist.txt");

        // Fallback: common app data
        if (!File.Exists(_blocklistPath))
        {
            _blocklistPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "ParentalControl", "blocklist.txt");
        }
    }

    public IReadOnlyList<string> BlockedDomains => _blockedDomains.AsReadOnly();

    public int Count => _blockedDomains.Count;

    public void Load()
    {
        try
        {
            if (!File.Exists(_blocklistPath))
            {
                _logger.LogWarning("Blocklist not found at {Path}, using empty list", _blocklistPath);
                _blockedDomains = new List<string>();
                return;
            }

            var domains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string line in File.ReadLines(_blocklistPath))
            {
                string trimmed = line.Trim();

                // Skip empty lines and comments
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#'))
                    continue;

                // Support "0.0.0.0 domain.com" format (hosts file format)
                if (trimmed.Contains(' '))
                {
                    string[] parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                        trimmed = parts[1];
                }

                // Remove www. prefix for canonical form
                string domain = trimmed.ToLowerInvariant().TrimStart('*').TrimStart('.');

                if (!string.IsNullOrEmpty(domain) && IsValidDomain(domain))
                    domains.Add(domain);
            }

            _blockedDomains = domains.ToList();
            _logger.LogInformation("Loaded {Count} domains from blocklist", _blockedDomains.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load blocklist from {Path}", _blocklistPath);
            _blockedDomains = new List<string>();
        }
    }

    private static bool IsValidDomain(string domain)
    {
        if (string.IsNullOrEmpty(domain)) return false;
        if (domain.Length > 253) return false;
        if (!domain.Contains('.')) return false;

        // Basic validation: only allow valid hostname characters
        foreach (char c in domain)
        {
            if (!char.IsLetterOrDigit(c) && c != '-' && c != '.')
                return false;
        }

        return true;
    }
}
