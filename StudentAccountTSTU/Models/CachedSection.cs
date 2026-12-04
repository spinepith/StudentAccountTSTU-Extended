using System;

namespace StudentAccountTSTU.Models;

internal sealed record CachedSection(
    string SectionName,
    string PayloadJson,
    DateTimeOffset SavedAt);
