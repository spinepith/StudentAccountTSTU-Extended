using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Ratings;
using StudentAccountTSTU.Services.Storage;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class RatingHistoryStoreTests {
    [Fact]
    public async Task AddAndGetHistory_OrdersChronologicallyAndFiltersByGroup() {
        var (store, _, cleanup) = CreateStore();
        try {
            var day2 = new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
            var day1 = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-41", 4, 20, "85", day2));
            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-41", 6, 25, "80", day1));
            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-42", 2, 10, "90", day1));

            var history = await store.GetHistoryAsync("ИСТ-41");

            Assert.Equal(2, history.Count);
            Assert.Equal(6, history[0].GroupRank);
            Assert.Equal(4, history[1].GroupRank);
        }
        finally {
            cleanup();
        }
    }

    [Fact]
    public async Task AddSnapshot_AllowsFirstSameDayUpdate_AndSkipsUnchangedDuplicates() {
        var (store, _, cleanup) = CreateStore();
        try {
            var t1 = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
            var t2 = new DateTimeOffset(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);
            var t3 = new DateTimeOffset(2026, 12, 4, 18, 0, 0, TimeSpan.Zero);

            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-41", 5, 22, "82", t1));
            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-41", 5, 22, "82", t2));
            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-41", 5, 22, "82", t3));

            var ist41 = await store.GetHistoryAsync("ИСТ-41");
            Assert.Equal(2, ist41.Count);

            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-41", 3, 18, "88", t3.AddHours(1)));
            ist41 = await store.GetHistoryAsync("ИСТ-41");
            Assert.Equal(3, ist41.Count);
        }
        finally {
            cleanup();
        }
    }

    [Fact]
    public async Task GetHistory_ReturnsEmptyWhenCorrupted_AndClearRemovesAll() {
        var (store, storage, cleanup) = CreateStore();
        try {
            await storage.SetStringAsync("rating_history", "{corrupted-json");
            Assert.Empty(await store.GetHistoryAsync("ИСТ-41"));

            await store.AddSnapshotAsync(new RatingSnapshot("ИСТ-41", 3, 12, "90", DateTimeOffset.UtcNow));
            Assert.Single(await store.GetHistoryAsync("ИСТ-41"));

            await store.ClearAsync();
            Assert.Empty(await store.GetHistoryAsync("ИСТ-41"));
        }
        finally {
            cleanup();
        }
    }

    private static (KeyValueRatingHistoryStore Store, FileKeyValueStorage Storage, Action Cleanup) CreateStore() {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-rating-{Guid.NewGuid():N}");
        var storage = new FileKeyValueStorage(dir);
        var store = new KeyValueRatingHistoryStore(storage);
        return (store, storage, () => {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        });
    }
}
