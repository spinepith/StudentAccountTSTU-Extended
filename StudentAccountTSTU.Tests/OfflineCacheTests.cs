using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Storage;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class OfflineCacheTests {
    private sealed record SamplePayload(string Name, int Score);

    [Fact]
    public async Task SetAndGet_RoundTripsDataAndMetadata() {
        var (cache, _, cleanup) = CreateCache();
        try {
            var savedAt = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
            await cache.SetAsync(OfflineCacheSections.UserData, new SamplePayload("Иванов", 95), savedAt);

            Assert.True(await cache.HasAnyAsync());
            Assert.Equal(savedAt, await cache.GetLatestSavedAtAsync());

            var loaded = await cache.GetAsync<SamplePayload>(OfflineCacheSections.UserData);
            Assert.NotNull(loaded);
            Assert.Equal("Иванов", loaded.Name);
            Assert.Equal(95, loaded.Score);

            var section = await cache.GetSectionAsync(OfflineCacheSections.UserData);
            Assert.NotNull(section);
            Assert.Equal(savedAt, section.SavedAt);
        }
        finally {
            cleanup();
        }
    }

    [Fact]
    public async Task RemoveAndClearAll_UpdatesHasAnyAndLatestDate() {
        var (cache, _, cleanup) = CreateCache();
        try {
            var t1 = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
            var t2 = new DateTimeOffset(2026, 12, 3, 15, 0, 0, TimeSpan.Zero);

            await cache.SetAsync("s1", new SamplePayload("A", 1), t1);
            await cache.SetAsync("s2", new SamplePayload("B", 2), t2);

            Assert.Equal(t2, await cache.GetLatestSavedAtAsync());

            await cache.RemoveAsync("s2");
            Assert.Null(await cache.GetAsync<SamplePayload>("s2"));
            Assert.Equal(t1, await cache.GetLatestSavedAtAsync());

            await cache.ClearAllAsync();
            Assert.False(await cache.HasAnyAsync());
            Assert.Null(await cache.GetLatestSavedAtAsync());
        }
        finally {
            cleanup();
        }
    }

    [Fact]
    public async Task GetAsync_ReturnsNull_WhenJsonOrIndexIsCorrupted() {
        var (cache, storage, cleanup) = CreateCache();
        try {
            await storage.SetStringAsync("offline_cache:broken", "{not-valid-json");
            await storage.SetStringAsync("offline_cache:_index", "{broken-index");

            Assert.Null(await cache.GetSectionAsync("broken"));
            Assert.Null(await cache.GetAsync<SamplePayload>("broken"));
            Assert.False(await cache.HasAnyAsync());
            Assert.Null(await cache.GetLatestSavedAtAsync());
        }
        finally {
            cleanup();
        }
    }

    private static (KeyValueOfflineCache Cache, FileKeyValueStorage Storage, Action Cleanup) CreateCache() {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-offline-{Guid.NewGuid():N}");
        var storage = new FileKeyValueStorage(dir);
        var cache = new KeyValueOfflineCache(storage);
        return (cache, storage, () => {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        });
    }
}
