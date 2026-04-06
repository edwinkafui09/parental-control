using System;

namespace ParentalControl.Core.Models
{
    /// <summary>Represents a single attempt to access a blocked domain.</summary>
    public class BlockedAttempt
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string Domain { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string BlockReason { get; set; } = string.Empty;
        public string MatchedPattern { get; set; } = string.Empty;
    }
}
