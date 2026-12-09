using System;

namespace StudentAccountTSTU.Models;

internal sealed record UpdateState(DateTimeOffset? LastCheckedAt = null, string? SkippedVersion = null);
