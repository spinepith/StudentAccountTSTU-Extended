using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Updates;

internal interface IReleaseClient {
    Task<IReadOnlyList<GitHubRelease>> GetReleasesAsync(CancellationToken cancellationToken = default);
}
