using System;
using System.Collections.Generic;
using System.Linq;

using WebAccount.Models;

namespace StudentAccountTSTU.Models;

internal sealed class MarksSnapshot {
    public DateTimeOffset Timestamp { get; set; }
    public Dictionary<string, Dictionary<string, string>> Subjects { get; set; } = new();

    public static MarksSnapshot FromLessons(
        IEnumerable<Marks.Lesson> lessons,
        string? currentUserName,
        DateTimeOffset? timestamp = null) {
        var snapshot = new MarksSnapshot {
            Timestamp = timestamp ?? DateTimeOffset.UtcNow
        };

        if (string.IsNullOrWhiteSpace(currentUserName))
            return snapshot;

        foreach (var lesson in lessons) {
            if (string.IsNullOrWhiteSpace(lesson.Name) || lesson.Students is null)
                continue;

            var student = lesson.Students.FirstOrDefault(
                s => string.Equals(s.Name, currentUserName, StringComparison.OrdinalIgnoreCase));

            if (student?.Marks is null)
                continue;

            var columnMarks = new Dictionary<string, string>();
            var headers = lesson.Headers;

            for (int i = 0; i < student.Marks.Count; i++) {
                string columnName = headers is not null && i + 1 < headers.Count && !string.IsNullOrWhiteSpace(headers[i + 1])
                    ? headers[i + 1]
                    : $"Колонка {i + 1}";

                columnMarks[columnName] = student.Marks[i]?.Trim() ?? string.Empty;
            }

            snapshot.Subjects[lesson.Name] = columnMarks;
        }

        return snapshot;
    }

    public MarksSnapshot MergeWith(MarksSnapshot partial) {
        var merged = new MarksSnapshot {
            Timestamp = partial.Timestamp,
            Subjects = new Dictionary<string, Dictionary<string, string>>()
        };

        foreach (var (subject, marks) in Subjects)
            merged.Subjects[subject] = new Dictionary<string, string>(marks);

        foreach (var (subject, marks) in partial.Subjects)
            merged.Subjects[subject] = new Dictionary<string, string>(marks);

        return merged;
    }
}
