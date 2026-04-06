using System;
using System.IO;
using System.Linq;
using ParentalControl.Core.Services;
using Xunit;

namespace ParentalControl.Tests;

/// <summary>Tests for EnhancedHostsFileManager.</summary>
public class EnhancedHostsFileManagerTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _hostsFile;
    private readonly EnhancedHostsFileManager _manager;

    public EnhancedHostsFileManagerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pctest_hosts_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
        _hostsFile = Path.Combine(_tempDir, "hosts");
        File.WriteAllText(_hostsFile, "127.0.0.1\tlocalhost\n");
        _manager = new EnhancedHostsFileManager(_hostsFile);
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Fact]
    public void UpdateHostsFile_ContainsMarkers()
    {
        _manager.UpdateHostsFile(new[] { "example.com" });
        var content = File.ReadAllText(_hostsFile);
        Assert.Contains("# PARENTAL_CONTROL_START", content);
        Assert.Contains("# PARENTAL_CONTROL_END", content);
    }

    [Fact]
    public void UpdateHostsFile_BlocksSpecifiedDomains()
    {
        _manager.UpdateHostsFile(new[] { "adultsite.com", "pornsite.net" });
        var content = File.ReadAllText(_hostsFile);
        Assert.Contains("0.0.0.0\tadultsite.com", content);
        Assert.Contains("0.0.0.0\tpornsite.net", content);
    }

    [Fact]
    public void UpdateHostsFile_AutoAddsWwwVariant()
    {
        _manager.UpdateHostsFile(new[] { "adultsite.com" });
        var content = File.ReadAllText(_hostsFile);
        Assert.Contains("0.0.0.0\twww.adultsite.com", content);
    }

    [Fact]
    public void UpdateHostsFile_PreservesExistingEntries()
    {
        _manager.UpdateHostsFile(new[] { "example.com" });
        var content = File.ReadAllText(_hostsFile);
        Assert.Contains("127.0.0.1\tlocalhost", content);
    }

    [Fact]
    public void UpdateHostsFile_ReplacesOldSectionOnSecondCall()
    {
        _manager.UpdateHostsFile(new[] { "site1.com" });
        _manager.UpdateHostsFile(new[] { "site2.com" });
        var content = File.ReadAllText(_hostsFile);

        // Only one START/END marker pair should exist
        Assert.Equal(1, CountOccurrences(content, "# PARENTAL_CONTROL_START"));
        Assert.Contains("0.0.0.0\tsite2.com", content);
    }

    [Fact]
    public void UpdateHostsFile_HandlesWildcardDomains()
    {
        _manager.UpdateHostsFile(new[] { "*.adultsite.com" });
        var content = File.ReadAllText(_hostsFile);
        Assert.Contains("0.0.0.0\tadultsite.com", content);
        Assert.Contains("0.0.0.0\twww.adultsite.com", content);
    }

    [Fact]
    public void RemoveParentalControlEntries_RemovesSection()
    {
        _manager.UpdateHostsFile(new[] { "example.com" });
        _manager.RemoveParentalControlEntries();
        var content = File.ReadAllText(_hostsFile);
        Assert.DoesNotContain("# PARENTAL_CONTROL_START", content);
    }

    [Fact]
    public void VerifyAndRepairHostsFile_ReappliesIfMissing()
    {
        // Start with no parental control section
        File.WriteAllText(_hostsFile, "127.0.0.1\tlocalhost\n");
        _manager.VerifyAndRepairHostsFile(new[] { "adultsite.com" });
        var content = File.ReadAllText(_hostsFile);
        Assert.Contains("# PARENTAL_CONTROL_START", content);
    }

    private static int CountOccurrences(string text, string pattern)
    {
        int count = 0, index = 0;
        while ((index = text.IndexOf(pattern, index, StringComparison.Ordinal)) != -1)
        {
            count++;
            index += pattern.Length;
        }
        return count;
    }
}
