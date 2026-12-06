using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Storage;

namespace StudentAccountTSTU.Services.Ratings;

internal sealed class KeyValueRatingHistoryStore : IRatingHistoryStore {
    private const string HistoryKey = "rating_history";
    private readonly IKeyValueStorage _storage;

    public KeyValueRatingHistoryStore(IKeyValueStorage storage) {
        _storage = storage;
    }

    public async Task<IReadOnlyList<RatingSnapshot>> GetHistoryAsync(string groupName) {
        if (string.IsNullOrWhiteSpace(groupName))
            return Array.Empty<RatingSnapshot>();

        var all = await LoadAllAsync();
        return all
            .Where(s => string.Equals(s.GroupName, groupName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.SavedAt)
            .ToList();
    }

    public async Task AddSnapshotAsync(RatingSnapshot snapshot) {
        if (string.IsNullOrWhiteSpace(snapshot.GroupName))
            return;

        var all = await LoadAllAsync();
        var targetDay = snapshot.SavedAt.ToLocalTime().Date;
        var groupSnapshots = all
            .Where(s => string.Equals(s.GroupName, snapshot.GroupName, StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.SavedAt)
            .ToList();

        var todaySnapshots = groupSnapshots
            .Where(s => s.SavedAt.ToLocalTime().Date == targetDay)
            .ToList();

        if (todaySnapshots.Count > 0 && groupSnapshots.Count >= 2) {
            var latestToday = todaySnapshots[^1];
            var unchanged = latestToday.GroupRank == snapshot.GroupRank
                && latestToday.InstituteRank == snapshot.InstituteRank
                && string.Equals(latestToday.Score, snapshot.Score, StringComparison.Ordinal);
            if (unchanged)
                return;
        }

        all.Add(snapshot);
        await SaveAllAsync(all);
    }

    public Task ClearAsync() => _storage.RemoveAsync(HistoryKey);

    private async Task<List<RatingSnapshot>> LoadAllAsync() {
        var json = await _storage.GetStringAsync(HistoryKey);
        if (string.IsNullOrWhiteSpace(json))
            return new List<RatingSnapshot>();

        try {
            return JsonSerializer.Deserialize<List<RatingSnapshot>>(json) ?? new List<RatingSnapshot>();
        }
        catch {
            return new List<RatingSnapshot>();
        }
    }

    private Task SaveAllAsync(List<RatingSnapshot> items) {
        var json = JsonSerializer.Serialize(items);
        return _storage.SetStringAsync(HistoryKey, json);
    }
}
