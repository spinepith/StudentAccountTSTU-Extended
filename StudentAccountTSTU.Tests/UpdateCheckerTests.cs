using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Updates;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class UpdateCheckerTests {
    private sealed class FakeReleaseClient(params GitHubRelease[] releases) : IReleaseClient {
        public Task<IReadOnlyList<GitHubRelease>> GetReleasesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GitHubRelease>>(releases);
    }

    [Fact]
    public async Task CheckAsync_ReturnsTheNewestStableVersionAboveCurrent() {
        var client = new FakeReleaseClient(
            new GitHubRelease { TagName = "v1.2.0" },
            new GitHubRelease { TagName = "v1.10.0" },
            new GitHubRelease { TagName = "v1.4.0" });
        var update = await new UpdateChecker(client).CheckAsync(new AppVersion(1, 3, 0));
        Assert.Equal(new AppVersion(1, 10, 0), update?.AvailableVersion);
    }

    [Fact]
    public async Task CheckAsync_SkipsPrereleaseAndDraftTags() {
        var client = new FakeReleaseClient(
            new GitHubRelease { TagName = "v9.0.0-rc.1", IsPrerelease = true },
            new GitHubRelease { TagName = "v8.0.0", IsDraft = true },
            new GitHubRelease { TagName = "v1.1.0" });
        var update = await new UpdateChecker(client).CheckAsync(new AppVersion(1, 0, 0));
        Assert.Equal(new AppVersion(1, 1, 0), update?.AvailableVersion);
    }

    [Fact]
    public async Task CheckAsync_ReturnsNullWhenNoNewStableReleaseExists() {
        var client = new FakeReleaseClient(new GitHubRelease { TagName = "v1.0.0" });
        Assert.Null(await new UpdateChecker(client).CheckAsync(new AppVersion(1, 0, 0)));
    }
}
