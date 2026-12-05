using System;

namespace StudentAccountTSTU.Models;

internal sealed record RatingSnapshot(
    string GroupName,
    int? GroupRank,
    int? InstituteRank,
    string? Score,
    DateTimeOffset SavedAt);
