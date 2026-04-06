using System;
using System.Collections.Generic;
using System.IO;

public class BlocklistManager
{
    private readonly List<string> _blockedDomains = new();
    private readonly string _blocklistPath;

    public BlocklistManager()
    {
        _blocklistPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ParentalControl", "blocklist.txt");
    }

    public void Load()
    {
        _blockedDomains.Clear();
        if (File.Exists(_blocklistPath))
        {
            foreach (var line in File.ReadAllLines(_blocklistPath))
            {
                var trimmed = line.Trim();
                if (!string.IsNullOrEmpty(trimmed) && !trimmed.StartsWith('#'))
                    _blockedDomains.Add(trimmed);
            }
        }
    }

    public void Save()
    {
        var dir = Path.GetDirectoryName(_blocklistPath);
        if (dir != null && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllLines(_blocklistPath, _blockedDomains);
    }

    public IReadOnlyList<string> GetBlockedDomains() => _blockedDomains.AsReadOnly();

    public void AddDomain(string domain)
    {
        if (!_blockedDomains.Any(d => string.Equals(d, domain, StringComparison.OrdinalIgnoreCase)))
        {
            _blockedDomains.Add(domain);
            Save();
        }
    }

    public void RemoveDomain(string domain)
    {
        _blockedDomains.RemoveAll(d => string.Equals(d, domain, StringComparison.OrdinalIgnoreCase));
        Save();
    }
}
