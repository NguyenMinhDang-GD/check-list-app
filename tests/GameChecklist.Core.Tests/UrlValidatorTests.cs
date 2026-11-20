using GameChecklist.Core.Services;

namespace GameChecklist.Core.Tests;

public sealed class UrlValidatorTests
{
    [Theory]
    [InlineData("https://eldenring.wiki.fextralife.com/Elden+Ring+Wiki", true)]
    [InlineData("http://localhost:8080/guide", true)]
    [InlineData("  https://example.com/a?b=1  ", true)]
    [InlineData("file:///C:/Windows/System32/calc.exe", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("cmd.exe", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsSafeHttpUrl_ValidatesStrictly(string? url, bool expected)
    {
        Assert.Equal(expected, UrlValidator.IsSafeHttpUrl(url));
    }
}
