using System;

namespace StudentAccountTSTU.Models;

internal sealed record RatingChartPoint(
    DateTimeOffset Date,
    int Rank,
    string? Score,
    string DateLabel,
    string TooltipText);
