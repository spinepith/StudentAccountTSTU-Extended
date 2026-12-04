using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace StudentAccountTSTU.Services.Offline;

internal partial class KeyValueOfflineCache {
    private const string IndexKey = "offline_cache:_index";

    public async Task<bool> HasAnyAsync() {
        var index = await LoadIndexAsync();
        return index.Count > 0;
    }

    public async Task<DateTimeOffset?> GetLatestSavedAtAsync() {
        var index = await LoadIndexAsync();
        if (index.Count == 0)
            return null;

        return index.Values.Max();
    }

    public async Task RemoveAsync(string sectionName) {
        if (string.IsNullOrWhiteSpace(sectionName))
            return;

        await _storage.RemoveAsync(GetStorageKey(sectionName));

        var index = await LoadIndexAsync();
        if (index.Remove(sectionName))
            await SaveIndexAsync(index);
    }

    public async Task ClearAllAsync() {
        var index = await LoadIndexAsync();
        foreach (var sectionName in index.Keys)
            await _storage.RemoveAsync(GetStorageKey(sectionName));

        await _storage.RemoveAsync(IndexKey);
    }

    protected async Task TrackSectionAsync(string sectionName, DateTimeOffset savedAt) {
        var index = await LoadIndexAsync();
        index[sectionName] = savedAt;
        await SaveIndexAsync(index);
    }

    private async Task<Dictionary<string, DateTimeOffset>> LoadIndexAsync() {
        var raw = await _storage.GetStringAsync(IndexKey);
        if (string.IsNullOrWhiteSpace(raw))
            return new Dictionary<string, DateTimeOffset>();

        try {
            return JsonSerializer.Deserialize<Dictionary<string, DateTimeOffset>>(raw)
                ?? new Dictionary<string, DateTimeOffset>();
        }
        catch {
            return new Dictionary<string, DateTimeOffset>();
        }
    }

    private Task SaveIndexAsync(Dictionary<string, DateTimeOffset> index) {
        if (index.Count == 0)
            return _storage.RemoveAsync(IndexKey);

        var raw = JsonSerializer.Serialize(index);
        return _storage.SetStringAsync(IndexKey, raw);
    }
}
