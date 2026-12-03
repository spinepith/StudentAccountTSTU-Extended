using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Storage;

using WebAccount.Models;

namespace StudentAccountTSTU.Services.Notifications;

internal sealed partial class MarksChangeTracker : ObservableObject {
    private const string UnseenChangesKey = "marks_unseen_changes";

    private readonly ISnapshotStore _snapshotStore;
    private readonly MarksDiffService _diffService;
    private readonly IKeyValueStorage _storage;
    private bool _initialized;

    public ObservableCollection<MarkChange> UnseenChanges { get; } = new();

    public bool HasUnseenChanges => UnseenChanges.Count > 0;
    public int UnseenCount => UnseenChanges.Count;

    public MarksChangeTracker(
        ISnapshotStore snapshotStore,
        MarksDiffService diffService,
        IKeyValueStorage storage) {
        _snapshotStore = snapshotStore;
        _diffService = diffService;
        _storage = storage;

        UnseenChanges.CollectionChanged += (_, _) => {
            OnPropertyChanged(nameof(HasUnseenChanges));
            OnPropertyChanged(nameof(UnseenCount));
        };
    }

    public async Task InitializeAsync() {
        if (_initialized)
            return;

        _initialized = true;
        var json = await _storage.GetStringAsync(UnseenChangesKey);
        if (string.IsNullOrWhiteSpace(json))
            return;

        try {
            var items = JsonSerializer.Deserialize<List<MarkChange>>(json);
            if (items is null)
                return;

            foreach (var item in items)
                UnseenChanges.Add(item);
        }
        catch {
            // Ignore corrupted persisted unseen changes.
        }
    }

    public async Task<IReadOnlyList<MarkChange>> ProcessFetchedLessonsAsync(
        IEnumerable<Marks.Lesson> lessons,
        string? currentUserName,
        bool isPartialSubject) {
        await InitializeAsync();

        var fetchedSnapshot = MarksSnapshot.FromLessons(lessons, currentUserName);
        if (fetchedSnapshot.Subjects.Count == 0)
            return Array.Empty<MarkChange>();

        var previous = await _snapshotStore.GetLatestSnapshotAsync();
        var nextSnapshot = isPartialSubject && previous is not null
            ? previous.MergeWith(fetchedSnapshot)
            : fetchedSnapshot;

        var detectedChanges = _diffService.ComputeDiff(previous, nextSnapshot);
        await _snapshotStore.SaveSnapshotAsync(nextSnapshot);

        if (detectedChanges.Count > 0) {
            foreach (var change in detectedChanges) {
                if (!UnseenChanges.Contains(change))
                    UnseenChanges.Add(change);
            }

            await PersistUnseenChangesAsync();
        }

        return detectedChanges;
    }

    public async Task MarkAsSeenAsync() {
        UnseenChanges.Clear();
        await _storage.RemoveAsync(UnseenChangesKey);
    }

    public async Task ClearAllAsync() {
        UnseenChanges.Clear();
        await _storage.RemoveAsync(UnseenChangesKey);
        await _snapshotStore.ClearAsync();
    }

    private Task PersistUnseenChangesAsync() {
        var json = JsonSerializer.Serialize(UnseenChanges.ToList());
        return _storage.SetStringAsync(UnseenChangesKey, json);
    }
}
