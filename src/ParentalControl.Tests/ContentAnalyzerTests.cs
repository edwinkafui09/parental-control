using System;
using System.IO;
using ParentalControl.Core.Services;
using Xunit;

namespace ParentalControl.Tests;

/// <summary>Tests for ContentAnalyzer URL analysis.</summary>
public class ContentAnalyzerTests : IDisposable
{
    private readonly string _tempDir;
    private readonly BlocklistManager _blocklistManager;
    private readonly ContentAnalyzer _analyzer;

    public ContentAnalyzerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "pctest_analyzer_" + Guid.NewGuid());
        Directory.CreateDirectory(_tempDir);
        _blocklistManager = new BlocklistManager(_tempDir);
        _analyzer = new ContentAnalyzer(_blocklistManager);
    }

    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    [Theory]
    [InlineData("https://pornhub.com/video/12345")]
    [InlineData("http://www.xvideos.com")]
    [InlineData("https://chaturbate.com/rooms")]
    [InlineData("https://onlyfans.com/creator")]
    [InlineData("https://nhentai.net/g/12345")]
    public void Analyse_KnownAdultDomain_IsBlocked(string url)
    {
        var result = _analyzer.Analyse(url);
        Assert.True(result.IsBlocked, $"Expected '{url}' to be blocked.");
        Assert.True(result.Confidence >= 90);
    }

    [Theory]
    [InlineData("https://www.google.com")]
    [InlineData("https://www.wikipedia.org")]
    [InlineData("https://github.com")]
    [InlineData("https://stackoverflow.com")]
    public void Analyse_SafeDomain_IsNotBlocked(string url)
    {
        var result = _analyzer.Analyse(url);
        Assert.False(result.IsBlocked, $"Expected '{url}' to be allowed.");
    }

    [Theory]
    [InlineData("https://video.pornhub.com/uploads/clip")]  // subdomain of blocked
    [InlineData("https://static.xvideos.com/images/thumb")]
    public void Analyse_SubdomainOfBlocked_IsBlocked(string url)
    {
        var result = _analyzer.Analyse(url);
        Assert.True(result.IsBlocked, $"Expected subdomain URL '{url}' to be blocked.");
    }

    [Theory]
    [InlineData("https://www.search.com/q=free+porn+videos")]
    [InlineData("https://example.com/path?q=xxx+content")]
    public void Analyse_AdultKeywordInUrl_IsBlocked(string url)
    {
        var result = _analyzer.Analyse(url);
        Assert.True(result.IsBlocked, $"Expected keyword-laden URL '{url}' to be blocked.");
    }

    [Fact]
    public void Analyse_NullOrEmpty_ReturnsClean()
    {
        Assert.False(_analyzer.Analyse(null!).IsBlocked);
        Assert.False(_analyzer.Analyse("").IsBlocked);
        Assert.False(_analyzer.Analyse("   ").IsBlocked);
    }

    [Fact]
    public void Analyse_AfterReload_RespectsNewDomains()
    {
        _blocklistManager.AddDomain("newblocked.example");
        _analyzer.Reload();
        var result = _analyzer.Analyse("https://newblocked.example/page");
        Assert.True(result.IsBlocked);
    }

    [Fact]
    public void Analyse_CustomAddedDomain_IsBlocked()
    {
        _blocklistManager.AddDomain("customadult.xxx");
        _analyzer.Reload();
        var result = _analyzer.Analyse("https://customadult.xxx");
        Assert.True(result.IsBlocked);
    }
}
