using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace StudentAccountTSTU.Services.Offline;

internal partial class KeyValueOfflineCache {
    public virtual Task<bool> HasAnyAsync() => Task.FromResult(false);
    public virtual Task<DateTimeOffset?> GetLatestSavedAtAsync() => Task.FromResult<DateTimeOffset?>(null);
    public virtual Task RemoveAsync(string sectionName) => _storage.RemoveAsync(GetStorageKey(sectionName));
    public virtual Task ClearAllAsync() => Task.CompletedTask;
    protected virtual Task TrackSectionAsync(string sectionName, DateTimeOffset savedAt) => Task.CompletedTask;
}
