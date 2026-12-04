using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Storage;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class OfflinePortalClientTests {
    [Fact]
    public async Task GetLessonsAndGroups_ReturnsCachedLists() {
        var (cache, client, cleanup) = CreateClient();
        try {
            var savedAt = new DateTimeOffset(2026, 12, 4, 14, 0, 0, TimeSpan.Zero);
            await cache.SetAsync(OfflineCacheSections.Lessons, new List<string> { "Физика", "Математика" }, savedAt);
            await cache.SetAsync(OfflineCacheSections.Groups, new List<string> { "ИСТ-41" }, savedAt);

            var lessons = await client.GetLessonsAsync();
            var groups = await client.GetGroupsAsync();

            Assert.Equal(new[] { "Физика", "Математика" }, lessons);
            Assert.Equal(new[] { "ИСТ-41" }, groups);
            Assert.Equal(savedAt, await client.GetSavedAtAsync(OfflineCacheSections.Lessons));
        }
        finally {
            cleanup();
        }
    }

    [Fact]
    public async Task GetMarks_SupportsSingleLessonAndAll() {
        var (cache, client, cleanup) = CreateClient();
        try {
            var lesson = new Marks.Lesson {
                Name = "Математика",
                Headers = new List<string> { "ФИО", "КТ1" },
                Students = new List<Marks.Student>()
            };
            await cache.SetAsync(OfflineCacheSections.MarksForLesson("Математика"), lesson);
            await cache.SetAsync(OfflineCacheSections.MarksAll, new List<Marks.Lesson> { lesson });

            var single = await client.GetMarksAsync("Математика");
            var all = await client.GetMarksAsync("Все");

            Assert.NotNull(single);
            Assert.Single(single);
            Assert.Equal("Математика", single[0].Name);
            Assert.NotNull(all);
            Assert.Single(all);
        }
        finally {
            cleanup();
        }
    }

    [Fact]
    public async Task MissingSections_ReturnNull() {
        var (_, client, cleanup) = CreateClient();
        try {
            Assert.Null(await client.GetUserDataAsync());
            Assert.Null(await client.GetScheduleAsync());
            Assert.Null(await client.GetReportCardAsync());
            Assert.Null(await client.GetMarksAsync("Нет такого предмета"));
            Assert.Null(await client.GetRatingAsync("Нет такой группы"));
            Assert.Null(await client.GetSavedAtAsync(OfflineCacheSections.Schedule));
        }
        finally {
            cleanup();
        }
    }

    private static (KeyValueOfflineCache Cache, OfflinePortalClient Client, Action Cleanup) CreateClient() {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-client-{Guid.NewGuid():N}");
        var storage = new FileKeyValueStorage(dir);
        var cache = new KeyValueOfflineCache(storage);
        var client = new OfflinePortalClient(cache);
        return (cache, client, () => {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        });
    }
}
