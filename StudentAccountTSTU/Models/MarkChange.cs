namespace StudentAccountTSTU.Models;

internal enum MarkChangeType {
    Added,
    Changed,
    Removed
}

internal sealed record MarkChange(
    string Subject,
    string Column,
    string? OldValue,
    string? NewValue,
    MarkChangeType Type) {
    public string DisplayText => Type switch {
        MarkChangeType.Added   => $"{Subject} ({Column}): {NewValue}",
        MarkChangeType.Changed => $"{Subject} ({Column}): {OldValue} → {NewValue}",
        MarkChangeType.Removed => $"{Subject} ({Column}): {OldValue} → —",
        _ => $"{Subject} ({Column})"
    };
}
