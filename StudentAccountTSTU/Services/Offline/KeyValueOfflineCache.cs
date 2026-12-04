using System;
using System.Text.Json;
using System.Threading.Tasks;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Storage;

namespace StudentAccountTSTU.Services.Offline;

internal partial class KeyValueOfflineCache : IOfflineCache {
    private const string SectionKeyPrefix = "offline_cache:";
    private readonly IKeyValueStorage _storage;

    public KeyValueOfflineCache(IKeyValueStorage storage) {
        _storage = storage;
    }

    public async Task<CachedSection?> GetSectionAsync(string sectionName) {
        if (string.IsNullOrWhiteSpace(sectionName))
            return null;

        var raw = await _storage.GetStringAsync(GetStorageKey(sectionName));
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        try {
            return JsonSerializer.Deserialize<CachedSection>(raw);
        }
        catch {
            return null;
        }
    }

    public async Task<T?> GetAsync<T>(string sectionName) {
        var section = await GetSectionAsync(sectionName);
        if (section is null || string.IsNullOrWhiteSpace(section.PayloadJson))
            return default;

        try {
            return JsonSerializer.Deserialize<T>(section.PayloadJson);
        }
        catch {
            return default;
        }
    }

    public async Task SetAsync<T>(string sectionName, T data, DateTimeOffset? savedAt = null) {
        if (string.IsNullOrWhiteSpace(sectionName) || data is null)
            return;

        var payloadJson = JsonSerializer.Serialize(data);
        var section = new CachedSection(sectionName, payloadJson, savedAt ?? DateTimeOffset.UtcNow);
        var raw = JsonSerializer.Serialize(section);

        await _storage.SetStringAsync(GetStorageKey(sectionName), raw);
        await TrackSectionAsync(sectionName, section.SavedAt);
    }

    private static string GetStorageKey(string sectionName) => SectionKeyPrefix + sectionName;
}
