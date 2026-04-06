using ParentalControlCore;

namespace ParentalControl.Tests;

public class ContentAnalyzerTests
{
    private readonly ContentAnalyzer _analyzer = new();

    [Theory]
    [InlineData("watch xxx hardcore porn videos free")]
    [InlineData("explicit pornography content 18+")]
    [InlineData("adult videos, nude photos, erotic content")]
    public void ScoreText_ExplicitContent_ScoreAboveThreshold(string text)
    {
        var score = _analyzer.ScoreText(text);
        Assert.True(score >= ContentAnalyzer.DefaultThreshold,
            $"Expected score >= {ContentAnalyzer.DefaultThreshold} but got {score:F4} for: {text}");
    }

    [Theory]
    [InlineData("latest technology news and reviews")]
    [InlineData("children's educational videos")]
    [InlineData("cooking recipes and meal planning")]
    [InlineData("")]
    public void ScoreText_SafeContent_ScoreBelowThreshold(string text)
    {
        var score = _analyzer.ScoreText(text);
        Assert.True(score < ContentAnalyzer.DefaultThreshold,
            $"Expected score < {ContentAnalyzer.DefaultThreshold} but got {score:F4} for: {text}");
    }

    [Fact]
    public void IsExplicit_ExplicitText_ReturnsTrue()
    {
        Assert.True(_analyzer.IsExplicit("watch porn xxx videos"));
    }

    [Fact]
    public void IsExplicit_SafeText_ReturnsFalse()
    {
        Assert.False(_analyzer.IsExplicit("news and weather updates"));
    }

    [Theory]
    [InlineData("https://example.com/watch?q=xxx+porn")]
    [InlineData("https://site.com/category/adult-nude-videos")]
    public void ScoreUrl_ExplicitPath_ScoreAboveThreshold(string url)
    {
        var score = _analyzer.ScoreUrl(url);
        Assert.True(score >= ContentAnalyzer.DefaultThreshold,
            $"Expected score >= {ContentAnalyzer.DefaultThreshold} but got {score:F4} for: {url}");
    }

    [Theory]
    [InlineData("https://google.com/search?q=weather")]
    [InlineData("https://github.com/dotnet/runtime")]
    public void ScoreUrl_SafeUrl_ScoreBelowThreshold(string url)
    {
        var score = _analyzer.ScoreUrl(url);
        Assert.True(score < ContentAnalyzer.DefaultThreshold,
            $"Expected score < {ContentAnalyzer.DefaultThreshold} but got {score:F4} for: {url}");
    }

    [Fact]
    public void ScoreText_NullOrEmpty_ReturnsZero()
    {
        Assert.Equal(0.0, _analyzer.ScoreText(null!));
        Assert.Equal(0.0, _analyzer.ScoreText(string.Empty));
        Assert.Equal(0.0, _analyzer.ScoreText("   "));
    }

    [Fact]
    public void ScoreUrl_InvalidUrl_ReturnsZero()
    {
        Assert.Equal(0.0, _analyzer.ScoreUrl("not-a-valid-url"));
    }
}
