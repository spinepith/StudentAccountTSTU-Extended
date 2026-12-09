using System;

namespace StudentAccountTSTU.Services.Updates;

internal static class UpdateCheckPolicy {
    internal static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    internal static bool IsDue(DateTimeOffset? lastCheckedAt, DateTimeOffset now) =>
        !lastCheckedAt.HasValue || now - lastCheckedAt.Value >= Interval;
}
