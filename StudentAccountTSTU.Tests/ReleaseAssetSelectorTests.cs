using System.Collections.Generic;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Updates;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ReleaseAssetSelectorTests {
    [Theory]
    [InlineData(ReleasePlatform.Windows, "StudentAccount-win-x64.exe")]
    [InlineData(ReleasePlatform.MacOS, "StudentAccount-macos-arm64.dmg")]
    [InlineData(ReleasePlatform.Linux, "StudentAccount-linux-x64.AppImage")]
    [InlineData(ReleasePlatform.Android, "StudentAccount-android.apk")]
    public void Select_ReturnsAssetForMatchingPlatform(ReleasePlatform platform, string expectedName) {
        var assets = new List<GitHubReleaseAsset> {
            new() { Name = "StudentAccount-win-x64.exe", DownloadUrl = "https://example.test/windows" },
            new() { Name = "StudentAccount-macos-arm64.dmg", DownloadUrl = "https://example.test/macos" },
            new() { Name = "StudentAccount-linux-x64.AppImage", DownloadUrl = "https://example.test/linux" },
            new() { Name = "StudentAccount-android.apk", DownloadUrl = "https://example.test/android" }
        };
        Assert.Equal(expectedName, ReleaseAssetSelector.Select(new GitHubRelease { Assets = assets }, platform)?.Name);
    }

    [Fact]
    public void Select_ReturnsNullWhenPlatformAssetIsMissing() =>
        Assert.Null(ReleaseAssetSelector.Select(new GitHubRelease(), ReleasePlatform.Android));

    [Fact]
    public void Select_DoesNotChooseInstallAssetForBrowser() =>
        Assert.Null(ReleaseAssetSelector.Select(new GitHubRelease { Assets = new() { new() { Name = "app.apk" } } }, ReleasePlatform.Browser));
}
