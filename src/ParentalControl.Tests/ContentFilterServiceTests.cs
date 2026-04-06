using ParentalControlCore;
using ParentalControlCore.Models;

namespace ParentalControl.Tests;

public class ContentFilterServiceTests
{
    private static ContentFilterService BuildService()
    {
        var tmpPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        var tmpDir  = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        return new ContentFilterService(
            new BlocklistManager(storePath: tmpPath),
            new ContentAnalyzer(),
            new AuditLogger(logDirectory: tmpDir, useEventLog: false));
    }

    [Fact]
    public async Task EvaluateDomain_BlockedByStaticList_ReturnsBlocked()
    {
        var svc    = BuildService();
        var result = await svc.EvaluateDomainAsync("pornhub.com");

        Assert.True(result.IsBlocked);
        Assert.Equal(1, result.Layer);
    }

    [Fact]
    public async Task EvaluateDomain_AdultKeywordInDomain_ReturnsBlocked()
    {
        var svc    = BuildService();
        var result = await svc.EvaluateDomainAsync("free-xxx-videos.net");

        Assert.True(result.IsBlocked);
        Assert.Equal(2, result.Layer);
    }

    [Fact]
    public async Task EvaluateDomain_SafeDomain_ReturnsAllowed()
    {
        var svc    = BuildService();
        var result = await svc.EvaluateDomainAsync("github.com");

        Assert.False(result.IsBlocked);
    }

    [Fact]
    public async Task EvaluateUrl_ExplicitPathContent_ReturnsBlocked()
    {
        var svc    = BuildService();
        var result = await svc.EvaluateUrlAsync("https://clean-domain.net/adult-xxx-porn-videos");

        Assert.True(result.IsBlocked);
        Assert.Equal(2, result.Layer);
    }

    [Fact]
    public async Task EvaluateUrl_WithExplicitPageContent_ReturnsBlocked()
    {
        var svc       = BuildService();
        var pageText   = "This site hosts pornography and explicit nude adult videos for adults 18+.";
        var result    = await svc.EvaluateUrlAsync("https://safe-looking-domain.com", pageText);

        Assert.True(result.IsBlocked);
        Assert.Equal(4, result.Layer);
    }

    [Fact]
    public async Task EvaluateUrl_SafeUrl_ReturnsAllowed()
    {
        var svc    = BuildService();
        var result = await svc.EvaluateUrlAsync("https://docs.microsoft.com/learn");

        Assert.False(result.IsBlocked);
    }
}
