using System;
using System.Collections.Generic;
using System.IO;

public class HostsFileManager
{
    private readonly string _hostsPath;

    public HostsFileManager()
    {
        _hostsPath = OperatingSystem.IsWindows()
            ? @"C:\Windows\System32\drivers\etc\hosts"
            : "/etc/hosts";
    }

    public void BlockDomain(string domain)
    {
        try
        {
            var entry = $"127.0.0.1 {domain}";
            var lines = File.ReadAllLines(_hostsPath);
            foreach (var line in lines)
            {
                if (line.Trim().Equals(entry, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            File.AppendAllText(_hostsPath, Environment.NewLine + entry);
        }
        catch (Exception)
        {
            // Ignore errors (e.g., insufficient permissions)
        }
    }

    public void UnblockDomain(string domain)
    {
        try
        {
            var entry = $"127.0.0.1 {domain}";
            var lines = File.ReadAllLines(_hostsPath);
            var filtered = new List<string>();
            foreach (var line in lines)
            {
                if (!line.Trim().Equals(entry, StringComparison.OrdinalIgnoreCase))
                    filtered.Add(line);
            }
            File.WriteAllLines(_hostsPath, filtered);
        }
        catch (Exception)
        {
            // Ignore errors
        }
    }
}
