using System.Collections.Generic;

namespace ParentalControl.Core.Models
{
    /// <summary>Category of blocked content.</summary>
    public class BlocklistCategory
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public List<string> Domains { get; set; } = new();
        public List<string> Patterns { get; set; } = new();
    }
}
