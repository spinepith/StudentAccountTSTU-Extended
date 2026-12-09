using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Updates;

internal sealed class UpdateChecker {
    private readonly IReleaseClient _releaseClient;

    internal UpdateChecker(IReleaseClient releaseClient) => _releaseClient = releaseClient;

    internal async Task<UpdateAvailability?> CheckAsync(AppVersion currentVersion, CancellationToken cancellationToken = default) {
        var releases = await _releaseClient.GetReleasesAsync(cancellationToken);
        var latest = releases
            .Where(release => !release.IsDraft && !release.IsPrerelease)
            .Select(release => AppVersion.TryParse(release.TagName, out var version) ? (Release: release, Version: version) : default)
            .Where(item => item.Version is not null)
            .OrderByDescending(item => item.Version)
            .FirstOrDefault();
        if (latest.Version is null || latest.Version.CompareTo(currentVersion) <= 0) return null;
        return new UpdateAvailability(currentVersion, latest.Version, latest.Release,
            ReleaseAssetSelector.Select(latest.Release, ReleasePlatformDetector.Current));
    }
}
