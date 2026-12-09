using StudentAccountTSTU.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class AppVersionTests {
    [Theory]
    [InlineData("v1.2.3", 1, 2, 3)]
    [InlineData("2.10.4-rc.1+build.9", 2, 10, 4)]
    public void TryParse_ReadsSemanticVersion(string value, int major, int minor, int patch) {
        Assert.True(AppVersion.TryParse(value, out var version));
        Assert.Equal(new AppVersion(major, minor, patch, value.Contains("-rc") ? "rc.1" : null), version);
    }

    [Theory]
    [InlineData("1.9.9", "1.10.0", -1)]
    [InlineData("1.0.0-rc.2", "1.0.0-rc.10", -1)]
    [InlineData("1.0.0-rc.1", "1.0.0", -1)]
    [InlineData("1.0.0", "1.0.0", 0)]
    public void CompareTo_FollowsSemanticVersionPrecedence(string left, string right, int expectedSign) {
        Assert.True(AppVersion.TryParse(left, out var leftVersion));
        Assert.True(AppVersion.TryParse(right, out var rightVersion));
        Assert.Equal(expectedSign, Math.Sign(leftVersion!.CompareTo(rightVersion)));
    }

    [Theory]
    [InlineData("1.2")]
    [InlineData("1.2.3.4")]
    [InlineData("1.2.x")]
    [InlineData("1.2.3-01")]
    public void TryParse_RejectsInvalidSemanticVersion(string value) => Assert.False(AppVersion.TryParse(value, out _));
}
