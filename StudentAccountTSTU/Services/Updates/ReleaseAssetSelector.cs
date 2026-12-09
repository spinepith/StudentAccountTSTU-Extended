using System;
using System.Linq;
using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Updates;

internal static class ReleaseAssetSelector {
    internal static GitHubReleaseAsset? Select(GitHubRelease release, ReleasePlatform platform) {
        if (platform is ReleasePlatform.Browser or ReleasePlatform.Unknown) return null;

        return release.Assets.FirstOrDefault(asset => Matches(asset.Name, platform));
    }

    private static bool Matches(string name, ReleasePlatform platform) {
        var lower = name.ToLowerInvariant();
        return platform switch {
            ReleasePlatform.Android => lower.EndsWith(".apk"),
            ReleasePlatform.Windows => lower.EndsWith(".msi") || lower.EndsWith(".exe") ||
                (lower.EndsWith(".zip") && (lower.Contains("windows") || lower.Contains("win-"))),
            ReleasePlatform.MacOS => lower.EndsWith(".dmg") || lower.EndsWith(".pkg") ||
                (lower.EndsWith(".zip") && (lower.Contains("macos") || lower.Contains("mac-") || lower.Contains("osx"))),
            ReleasePlatform.Linux => lower.EndsWith(".appimage") || lower.EndsWith(".deb") || lower.EndsWith(".rpm") ||
                ((lower.EndsWith(".tar.gz") || lower.EndsWith(".zip")) && lower.Contains("linux")),
            _ => false
        };
    }
}
