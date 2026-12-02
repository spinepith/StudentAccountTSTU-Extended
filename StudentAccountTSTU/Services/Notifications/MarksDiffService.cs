using System;
using System.Collections.Generic;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Notifications;

internal sealed class MarksDiffService {
    public IReadOnlyList<MarkChange> ComputeDiff(MarksSnapshot? previous, MarksSnapshot current) {
        if (previous is null)
            return Array.Empty<MarkChange>();

        var changes = new List<MarkChange>();

        foreach (var (subject, currentColumns) in current.Subjects) {
            if (!previous.Subjects.TryGetValue(subject, out var previousColumns)) {
                foreach (var (column, newValue) in currentColumns) {
                    if (!string.IsNullOrWhiteSpace(newValue))
                        changes.Add(new MarkChange(subject, column, null, newValue, MarkChangeType.Added));
                }
                continue;
            }

            foreach (var (column, newValue) in currentColumns) {
                var hasPrevious = previousColumns.TryGetValue(column, out var oldValue) && !string.IsNullOrWhiteSpace(oldValue);
                var hasCurrent = !string.IsNullOrWhiteSpace(newValue);

                if (!hasPrevious && hasCurrent) {
                    changes.Add(new MarkChange(subject, column, null, newValue, MarkChangeType.Added));
                }
                else if (hasPrevious && !hasCurrent) {
                    changes.Add(new MarkChange(subject, column, oldValue, null, MarkChangeType.Removed));
                }
                else if (hasPrevious && hasCurrent && !string.Equals(oldValue?.Trim(), newValue.Trim(), StringComparison.Ordinal)) {
                    changes.Add(new MarkChange(subject, column, oldValue, newValue, MarkChangeType.Changed));
                }
            }

            foreach (var (column, oldValue) in previousColumns) {
                if (!currentColumns.ContainsKey(column) && !string.IsNullOrWhiteSpace(oldValue))
                    changes.Add(new MarkChange(subject, column, oldValue, null, MarkChangeType.Removed));
            }
        }

        foreach (var (subject, previousColumns) in previous.Subjects) {
            if (current.Subjects.ContainsKey(subject))
                continue;

            foreach (var (column, oldValue) in previousColumns) {
                if (!string.IsNullOrWhiteSpace(oldValue))
                    changes.Add(new MarkChange(subject, column, oldValue, null, MarkChangeType.Removed));
            }
        }

        return changes;
    }
}
