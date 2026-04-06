using ParentalControlCore;

namespace ParentalControl.Tests;

public class BlocklistManagerTests
{
    [Fact]
    public void IsBlocked_DefaultDomain_ReturnsTrue()
    {
        var mgr = new BlocklistManager(storePath: null);
        Assert.True(mgr.IsBlocked("pornhub.com"));
    }

    [Fact]
    public void IsBlocked_WithWwwPrefix_ReturnsTrue()
    {
        var mgr = new BlocklistManager(storePath: null);
        // www. prefix should be normalised away
        Assert.True(mgr.IsBlocked("www.xvideos.com"));
    }

    [Fact]
    public void IsBlocked_SafeDomain_ReturnsFalse()
    {
        var mgr = new BlocklistManager(storePath: null);
        Assert.False(mgr.IsBlocked("google.com"));
    }

    [Fact]
    public void AddUserDomain_ThenIsBlocked_ReturnsTrue()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var mgr = new BlocklistManager(storePath: tmp);
            mgr.AddUserDomain("example-test-block.com");
            Assert.True(mgr.IsBlocked("example-test-block.com"));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    [Fact]
    public void RemoveUserDomain_RemovesIt()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var mgr = new BlocklistManager(storePath: tmp);
            mgr.AddUserDomain("remove-me.com");
            Assert.True(mgr.IsBlocked("remove-me.com"));
            Assert.True(mgr.RemoveUserDomain("remove-me.com"));
            Assert.False(mgr.IsBlocked("remove-me.com"));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    [Fact]
    public void RemoveUserDomain_CannotRemoveDefault()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var mgr = new BlocklistManager(storePath: tmp);
            // pornhub.com is in the default list (not user-added)
            Assert.False(mgr.RemoveUserDomain("pornhub.com"));
            // Should still be blocked
            Assert.True(mgr.IsBlocked("pornhub.com"));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    [Theory]
    [InlineData("xxxvideo.net")]
    [InlineData("free-porn-tube.com")]
    [InlineData("liveadultcam.tv")]
    [InlineData("sexstories.net")]
    [InlineData("nudemodels.photos")]
    public void MatchesAdultPattern_AdultDomain_ReturnsTrue(string domain)
    {
        var mgr = new BlocklistManager(storePath: null);
        Assert.True(mgr.MatchesAdultPattern(domain));
    }

    [Theory]
    [InlineData("bbc.co.uk")]
    [InlineData("wikipedia.org")]
    [InlineData("github.com")]
    public void MatchesAdultPattern_SafeDomain_ReturnsFalse(string domain)
    {
        var mgr = new BlocklistManager(storePath: null);
        Assert.False(mgr.MatchesAdultPattern(domain));
    }

    [Fact]
    public void IsBlocked_SubdomainOfBlockedDomain_ReturnsTrue()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var mgr = new BlocklistManager(storePath: tmp);
            mgr.AddUserDomain("badsite.com");
            Assert.True(mgr.IsBlocked("sub.badsite.com"));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    [Fact]
    public void Persistence_SavesAndLoadsUserDomains()
    {
        var tmp = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var mgr1 = new BlocklistManager(storePath: tmp);
            mgr1.AddUserDomain("persist-test.com");

            var mgr2 = new BlocklistManager(storePath: tmp);
            Assert.True(mgr2.IsBlocked("persist-test.com"));
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}
