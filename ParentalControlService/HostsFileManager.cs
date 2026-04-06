using System.Text;

namespace ParentalControlService;

/// <summary>
/// Manages the Windows hosts file to block adult content domains.
/// </summary>
public class HostsFileManager
{
    private const string HostsFilePath = @"C:\Windows\System32\drivers\etc\hosts";
    private const string BlockMarkerStart = "# === ParentalControl BLOCK START ===";
    private const string BlockMarkerEnd = "# === ParentalControl BLOCK END ===";
    private const string BlockTarget = "127.0.0.1";

    private readonly ILogger<HostsFileManager> _logger;

    public HostsFileManager(ILogger<HostsFileManager> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Applies the domain blocklist to the Windows hosts file.
    /// </summary>
    public void ApplyBlocklist(IReadOnlyList<string> domains)
    {
        try
        {
            string existingContent = ReadHostsFile();
            string cleanContent = RemoveParentalControlEntries(existingContent);

            var sb = new StringBuilder(cleanContent);

            if (cleanContent.Length > 0 && !cleanContent.EndsWith(Environment.NewLine))
                sb.AppendLine();

            sb.AppendLine(BlockMarkerStart);
            sb.AppendLine($"# Applied: {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Domains: {domains.Count}");

            foreach (string domain in domains)
            {
                sb.AppendLine($"{BlockTarget} {domain}");
                // Also block www subdomain
                if (!domain.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                    sb.AppendLine($"{BlockTarget} www.{domain}");
            }

            sb.AppendLine(BlockMarkerEnd);

            WriteHostsFile(sb.ToString());
            _logger.LogInformation("Applied blocklist with {Count} domains to hosts file", domains.Count);
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogError("Access denied writing to hosts file. Service must run as Administrator.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply blocklist to hosts file");
        }
    }

    /// <summary>
    /// Removes all parental control entries from the hosts file.
    /// </summary>
    public void RemoveBlocklist()
    {
        try
        {
            string existingContent = ReadHostsFile();
            string cleanContent = RemoveParentalControlEntries(existingContent);
            WriteHostsFile(cleanContent);
            _logger.LogInformation("Removed all parental control entries from hosts file");
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogError("Access denied writing to hosts file. Service must run as Administrator.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to remove blocklist from hosts file");
        }
    }

    /// <summary>
    /// Checks whether the blocklist is currently applied to the hosts file.
    /// </summary>
    public bool IsBlocklistApplied()
    {
        try
        {
            string content = ReadHostsFile();
            return content.Contains(BlockMarkerStart, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private string ReadHostsFile()
    {
        if (!File.Exists(HostsFilePath))
        {
            _logger.LogWarning("Hosts file not found at {Path}", HostsFilePath);
            return string.Empty;
        }

        return File.ReadAllText(HostsFilePath, Encoding.UTF8);
    }

    private void WriteHostsFile(string content)
    {
        File.WriteAllText(HostsFilePath, content, Encoding.UTF8);
    }

    private static string RemoveParentalControlEntries(string content)
    {
        if (string.IsNullOrEmpty(content))
            return content;

        int startIdx = content.IndexOf(BlockMarkerStart, StringComparison.OrdinalIgnoreCase);
        int endIdx = content.IndexOf(BlockMarkerEnd, StringComparison.OrdinalIgnoreCase);

        if (startIdx < 0)
            return content;

        if (endIdx < 0)
        {
            // Marker start found but no end - remove from start to end of file
            return content[..startIdx].TrimEnd();
        }

        int endOfBlock = endIdx + BlockMarkerEnd.Length;

        // Skip trailing newline after end marker
        if (endOfBlock < content.Length && content[endOfBlock] == '\r') endOfBlock++;
        if (endOfBlock < content.Length && content[endOfBlock] == '\n') endOfBlock++;

        return content[..startIdx] + content[endOfBlock..];
    }
}
