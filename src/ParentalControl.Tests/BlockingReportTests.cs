using System;
using System.IO;
using System.Linq;
using ParentalControl.Core.Services;
using Xunit;

namespace ParentalControl.Tests;

/// <summary>Tests for BlockingReport.</summary>
public class BlockingReportTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BlockingReport _report;

    public BlockingReportTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pctest_report_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
        _report = new BlockingReport(_tempDir);
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Fact]
    public void Record_IncrementsTotalAttempts()
    {
        _report.Record("pornhub.com", "Adult Video", "On blocklist");
        Assert.Equal(1, _report.TotalAttempts);
    }

    [Fact]
    public void GetHistory_ReturnsNewestFirst()
    {
        _report.Record("site1.xxx", "Adult", "test");
        _report.Record("site2.xxx", "Adult", "test");

        var history = _report.GetHistory();
        Assert.True(history[0].Timestamp >= history[1].Timestamp);
    }

    [Fact]
    public void GetAttemptsByCategory_GroupsCorrectly()
    {
        _report.Record("a.xxx", "Cat1", "test");
        _report.Record("b.xxx", "Cat1", "test");
        _report.Record("c.xxx", "Cat2", "test");

        var byCat = _report.GetAttemptsByCategory();
        Assert.Equal(2, byCat["Cat1"]);
        Assert.Equal(1, byCat["Cat2"]);
    }

    [Fact]
    public void GetTopBlockedDomains_ReturnsOrderedByCount()
    {
        _report.Record("top.xxx", "Cat", "test");
        _report.Record("top.xxx", "Cat", "test");
        _report.Record("other.xxx", "Cat", "test");

        var top = _report.GetTopBlockedDomains(2);
        Assert.Equal("top.xxx", top[0].Domain);
        Assert.Equal(2, top[0].Count);
    }

    [Fact]
    public void SaveAndReloadHistory_PersistsAttempts()
    {
        _report.Record("persist.xxx", "Adult", "test");
        _report.SaveHistory();

        var reloaded = new BlockingReport(_tempDir);
        Assert.Equal(1, reloaded.TotalAttempts);
        Assert.Equal("persist.xxx", reloaded.GetHistory().First().Domain);
    }

    [Fact]
    public void GenerateTextReport_ContainsSections()
    {
        _report.Record("pornhub.com", "Adult Video", "On blocklist");
        var text = _report.GenerateTextReport();
        Assert.Contains("PARENTAL CONTROL", text);
        Assert.Contains("By Category", text);
        Assert.Contains("Top", text);
    }

    [Fact]
    public void GenerateJsonReport_IsValidJson()
    {
        _report.Record("site.xxx", "Adult", "test");
        var json = _report.GenerateJsonReport();
        // Should deserialize without exception
        var doc = System.Text.Json.JsonDocument.Parse(json);
        Assert.True(doc.RootElement.TryGetProperty("TotalAttempts", out _));
    }
}
