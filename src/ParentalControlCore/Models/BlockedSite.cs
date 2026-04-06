namespace ParentalControlCore.Models;

/// <summary>Represents a domain entry in the blocklist.</summary>
public class BlockedSite
{
    public string Domain { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    public bool IsUserAdded { get; set; }
}
