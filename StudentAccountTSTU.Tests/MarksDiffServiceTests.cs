using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notifications;
using StudentAccountTSTU.Services.Storage;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class MarksDiffServiceTests {
    private readonly MarksDiffService _diffService = new();

    [Fact]
    public void ComputeDiff_DetectsAddedMarkInExistingSubject() {
        var previous = CreateSnapshot(("Математика", new() { ["КТ1"] = "15", ["КТ2"] = "" }));
        var current = CreateSnapshot(("Математика", new() { ["КТ1"] = "15", ["КТ2"] = "18" }));

        var changes = _diffService.ComputeDiff(previous, current);

        var change = Assert.Single(changes);
        Assert.Equal("Математика", change.Subject);
        Assert.Equal("КТ2", change.Column);
        Assert.Null(change.OldValue);
        Assert.Equal("18", change.NewValue);
        Assert.Equal(MarkChangeType.Added, change.Type);
    }

    [Fact]
    public void ComputeDiff_DetectsAddedSubjectMarks() {
        var previous = CreateSnapshot(("Математика", new() { ["КТ1"] = "15" }));
        var current = CreateSnapshot(
            ("Математика", new() { ["КТ1"] = "15" }),
            ("Физика", new() { ["КТ1"] = "20", ["КТ2"] = "" })
        );

        var changes = _diffService.ComputeDiff(previous, current);

        var change = Assert.Single(changes);
        Assert.Equal("Физика", change.Subject);
        Assert.Equal("КТ1", change.Column);
        Assert.Equal("20", change.NewValue);
        Assert.Equal(MarkChangeType.Added, change.Type);
    }

    [Fact]
    public void ComputeDiff_DetectsChangedMark() {
        var previous = CreateSnapshot(("Физика", new() { ["КТ1"] = "12" }));
        var current = CreateSnapshot(("Физика", new() { ["КТ1"] = "19" }));

        var changes = _diffService.ComputeDiff(previous, current);

        var change = Assert.Single(changes);
        Assert.Equal("Физика", change.Subject);
        Assert.Equal("КТ1", change.Column);
        Assert.Equal("12", change.OldValue);
        Assert.Equal("19", change.NewValue);
        Assert.Equal(MarkChangeType.Changed, change.Type);
        Assert.Equal("Физика (КТ1): 12 → 19", change.DisplayText);
    }

    [Fact]
    public void ComputeDiff_DetectsRemovedMarkWhenClearedOrColumnDropped() {
        var previous = CreateSnapshot(("История", new() { ["КТ1"] = "14", ["КТ2"] = "16" }));
        var current = CreateSnapshot(("История", new() { ["КТ1"] = "" }));

        var changes = _diffService.ComputeDiff(previous, current);

        Assert.Equal(2, changes.Count);
        Assert.All(changes, c => Assert.Equal(MarkChangeType.Removed, c.Type));
        Assert.Contains(changes, c => c.Column == "КТ1" && c.OldValue == "14" && c.NewValue is null);
        Assert.Contains(changes, c => c.Column == "КТ2" && c.OldValue == "16" && c.NewValue is null);
    }

    [Fact]
    public void MergeWith_UpdatesTargetSubjectAndKeepsOthers() {
        var existing = CreateSnapshot(
            ("Математика", new() { ["КТ1"] = "15" }),
            ("Физика", new() { ["КТ1"] = "10" })
        );
        var partial = CreateSnapshot(("Физика", new() { ["КТ1"] = "17" }));

        var merged = existing.MergeWith(partial);

        Assert.Equal("15", merged.Subjects["Математика"]["КТ1"]);
        Assert.Equal("17", merged.Subjects["Физика"]["КТ1"]);
    }

    [Fact]
    public void ComputeDiff_ReturnsEmpty_OnFirstRunWithoutSnapshot() {
        var current = CreateSnapshot(("Математика", new() { ["КТ1"] = "15", ["КТ2"] = "20" }));

        var changes = _diffService.ComputeDiff(null, current);

        Assert.Empty(changes);
    }

    [Fact]
    public void ComputeDiff_ReturnsEmpty_WhenMarksAreUnchanged() {
        var previous = CreateSnapshot(("Математика", new() { ["КТ1"] = "15", ["КТ2"] = "" }));
        var current = CreateSnapshot(("Математика", new() { ["КТ1"] = " 15 ", ["КТ2"] = "   " }));

        var changes = _diffService.ComputeDiff(previous, current);

        Assert.Empty(changes);
    }

    [Fact]
    public async Task SnapshotStore_ReturnsNullOnFirstRun_AndPersistsSnapshot() {
        var tempDir = Path.Combine(Path.GetTempPath(), $"tstu-test-{Guid.NewGuid():N}");
        try {
            var storage = new FileKeyValueStorage(tempDir);
            var store = new KeyValueSnapshotStore(storage);

            Assert.Null(await store.GetLatestSnapshotAsync());

            var snapshot = CreateSnapshot(("Программирование", new() { ["КТ1"] = "25" }));
            await store.SaveSnapshotAsync(snapshot);

            var loaded = await store.GetLatestSnapshotAsync();
            Assert.NotNull(loaded);
            Assert.Equal("25", loaded.Subjects["Программирование"]["КТ1"]);
        }
        finally {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private static MarksSnapshot CreateSnapshot(params (string Subject, Dictionary<string, string> Columns)[] entries) {
        var snapshot = new MarksSnapshot {
            Timestamp = DateTimeOffset.UtcNow
        };
        foreach (var (subject, columns) in entries)
            snapshot.Subjects[subject] = columns;
        return snapshot;
    }
}
