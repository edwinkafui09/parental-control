using System;
using System.IO;
using System.Linq;
using ParentalControl.Core.Services;
using Xunit;

namespace ParentalControl.Tests;

/// <summary>Tests for BlocklistManager.</summary>
public class BlocklistManagerTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BlocklistManager _manager;

    public BlocklistManagerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pctest_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
        _manager = new BlocklistManager(_tempDir);
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Fact]
    public void LoadBlocklist_ReturnsBuiltInDomains()
    {
        var list = _manager.LoadBlocklist();
        Assert.NotEmpty(list);
        Assert.Contains("pornhub.com", list, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("chaturbate.com", list, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void AddDomain_AppearsInBlocklist()
    {
        _manager.AddDomain("testadult.com");
        var list = _manager.LoadBlocklist();
        Assert.Contains("testadult.com", list, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void RemoveDomain_DisappearsFromFlatList()
    {
        _manager.AddDomain("removeme.xxx");
        _manager.RemoveDomain("removeme.xxx");
        // Custom flat file should no longer contain it
        var path = Path.Combine(_tempDir, "blocklist.txt");
        if (File.Exists(path))
            Assert.DoesNotContain("removeme.xxx", File.ReadAllText(path));
    }

    [Fact]
    public void MergeExternalBlocklist_AddsNewDomains()
    {
        var file = Path.Combine(_tempDir, "ext.txt");
        File.WriteAllLines(file, new[] { "external1.xxx", "external2.xxx", "# comment" });

        var added = _manager.MergeExternalBlocklist(file, "Imported");
        Assert.Equal(2, added);

        var categories = _manager.LoadCategories();
        var imported = categories.First(c => c.Name == "Imported");
        Assert.Contains("external1.xxx", imported.Domains);
        Assert.Contains("external2.xxx", imported.Domains);
    }

    [Fact]
    public void MergeExternalBlocklist_NoDuplicates()
    {
        var file = Path.Combine(_tempDir, "ext2.txt");
        File.WriteAllLines(file, new[] { "dup.xxx", "dup.xxx" });

        int first = _manager.MergeExternalBlocklist(file, "Imported");
        int second = _manager.MergeExternalBlocklist(file, "Imported");

        Assert.Equal(1, first);
        Assert.Equal(0, second); // already present
    }

    [Fact]
    public void GetCategoryStats_ReturnsAllEnabledCategories()
    {
        var stats = _manager.GetCategoryStats();
        Assert.NotEmpty(stats);
        // Every category should have at least one domain
        foreach (var (_, count) in stats)
            Assert.True(count > 0);
    }

    [Fact]
    public void SaveAndReloadCategories_RoundTrips()
    {
        var cats = _manager.LoadCategories();
        cats[0].IsEnabled = false;
        _manager.SaveCategories(cats);

        var reloaded = _manager.LoadCategories();
        Assert.False(reloaded[0].IsEnabled);
    }
}
