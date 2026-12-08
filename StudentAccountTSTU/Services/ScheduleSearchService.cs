using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using StudentAccountTSTU.Models;
using WebAccount.Models;

namespace StudentAccountTSTU.Services;

internal static class ScheduleSearchService {
    internal static string Normalize(string? value) {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var normalized = value.Trim().Replace('ё', 'е').Replace('Ё', 'Е').ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var pendingSpace = false;
        foreach (var character in normalized) {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsWhiteSpace(character)) { pendingSpace = builder.Length > 0; continue; }
            if (pendingSpace) builder.Append(' ');
            builder.Append(character);
            pendingSpace = false;
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    internal static IReadOnlyList<ScheduleSearchResult> Search(Schedule? schedule, string? query) {
        var normalizedQuery = ScheduleTextNormalizer.Normalize(query);
        if (schedule is null || normalizedQuery.Length == 0) return Array.Empty<ScheduleSearchResult>();

        var results = new List<ScheduleSearchResult>();
        AddWeek(schedule.OddWeek, 1, normalizedQuery, query!, results);
        AddWeek(schedule.EvenWeek, 2, normalizedQuery, query!, results);
        return results.OrderBy(result => result.WeekNumber)
            .ThenBy(result => DayOrder(result.Lesson.Day))
            .ThenBy(result => TimeOrder(result.Lesson.Pair))
            .ThenBy(result => result.Lesson.Pair, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static void AddWeek(IReadOnlyList<Schedule.Lesson>? lessons, int week, string query, string displayQuery, List<ScheduleSearchResult> results) {
        if (lessons is null) return;
        foreach (var lesson in lessons) {
            var searchableFields = new[] { lesson.Subject, lesson.Teacher, lesson.Room, lesson.Type, lesson.Pair };
            if (searchableFields.Any(field => ScheduleTextNormalizer.Normalize(field).Contains(query, StringComparison.Ordinal)))
                results.Add(new(lesson, week, displayQuery.Trim()));
        }
    }

    private static int DayOrder(string? day) => ScheduleTextNormalizer.Normalize(day) switch {
        "пн" or "понедельник" => 1, "вт" or "вторник" => 2, "ср" or "среда" => 3,
        "чт" or "четверг" => 4, "пт" or "пятница" => 5, "сб" or "суббота" => 6,
        "вс" or "воскресенье" => 7, _ => 8
    };

    private static long TimeOrder(string? value) {
        var clockTime = Regex.Match(value ?? string.Empty, @"\d{1,2}:\d{2}");
        if (clockTime.Success && TimeSpan.TryParse(clockTime.Value, CultureInfo.InvariantCulture, out var time)) return time.Ticks;
        return long.TryParse(value, out var number) ? number : long.MaxValue;
    }
}
