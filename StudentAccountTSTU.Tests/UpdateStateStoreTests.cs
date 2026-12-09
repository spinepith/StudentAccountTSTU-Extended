using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using StudentAccountTSTU.Services.Storage;
using StudentAccountTSTU.Services.Updates;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class UpdateStateStoreTests {
    private sealed class MemoryStorage : IKeyValueStorage {
        private readonly Dictionary<string, string> _values = new();
        public Task<string?> GetStringAsync(string key) => Task.FromResult(_values.TryGetValue(key, out var value) ? value : null);
        public Task SetStringAsync(string key, string value) { _values[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { _values.Remove(key); return Task.CompletedTask; }
    }

    [Fact]
    public void IsDue_UsesTwentyFourHourInterval() {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
        Assert.True(UpdateCheckPolicy.IsDue(null, now));
        Assert.False(UpdateCheckPolicy.IsDue(now.AddHours(-23).AddMinutes(-59), now));
        Assert.True(UpdateCheckPolicy.IsDue(now.AddHours(-24), now));
    }

    [Fact]
    public async Task StateStore_PersistsThrottleAndSkippedVersionTogether() {
        var store = new UpdateStateStore(new MemoryStorage());
        var checkedAt = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

        await store.SetLastCheckedAtAsync(checkedAt);
        await store.SetSkippedVersionAsync("2.0.0");

        var state = await store.GetAsync();
        Assert.Equal(checkedAt, state.LastCheckedAt);
        Assert.Equal("2.0.0", state.SkippedVersion);
    }

    [Fact]
    public async Task StateStore_HandlesCorruptedPersistedData() {
        var storage = new MemoryStorage();
        await storage.SetStringAsync("update_checker:state", "{invalid");
        Assert.Null((await new UpdateStateStore(storage).GetAsync()).LastCheckedAt);
    }
}
