using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notes;
using StudentAccountTSTU.Services.Storage;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class NotesStoreTests {
    [Fact]
    public async Task SaveAndGetNote_PersistsAcrossInstancesAndNormalizesLookup() {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-notes-{Guid.NewGuid():N}");
        try {
            var storage1 = new FileKeyValueStorage(dir);
            var store1 = new KeyValueNotesStore(storage1);

            var updatedAt = new DateTimeOffset(2026, 12, 6, 10, 30, 0, TimeSpan.Zero);
            await store1.SaveNoteAsync(new SubjectNote("  Математика  ", "Подготовиться к КТ2", updatedAt));

            var storage2 = new FileKeyValueStorage(dir);
            var store2 = new KeyValueNotesStore(storage2);

            var loaded = await store2.GetNoteAsync("математика");
            Assert.NotNull(loaded);
            Assert.Equal("Математика", loaded.SubjectKey);
            Assert.Equal("Подготовиться к КТ2", loaded.Text);
            Assert.Equal(updatedAt, loaded.UpdatedAt);
        }
        finally {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteAndClearAll_RemovesNotesAndHandlesCorruptedJson() {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-notes-{Guid.NewGuid():N}");
        try {
            var storage = new FileKeyValueStorage(dir);
            var store = new KeyValueNotesStore(storage);

            await storage.SetStringAsync("subject_notes", "{broken-json");
            Assert.Empty(await store.GetAllNotesAsync());

            await store.SaveNoteAsync(new SubjectNote("Физика", "Лабораторная 3", DateTimeOffset.UtcNow));
            await store.SaveNoteAsync(new SubjectNote("История", "Доклад", DateTimeOffset.UtcNow));

            await store.DeleteNoteAsync("Физика");
            Assert.Null(await store.GetNoteAsync("Физика"));
            Assert.NotNull(await store.GetNoteAsync("История"));

            await store.SaveNoteAsync(new SubjectNote("История", "   ", DateTimeOffset.UtcNow));
            Assert.Null(await store.GetNoteAsync("История"));

            await store.SaveNoteAsync(new SubjectNote("Химия", "Тест", DateTimeOffset.UtcNow));
            await store.ClearAllAsync();
            Assert.Empty(await store.GetAllNotesAsync());
        }
        finally {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Theory]
    [InlineData("Алгоритмы / Структуры данных (ч. 1)")]
    [InlineData("Физика: \"Механика\" & Оптика")]
    [InlineData("Иностранный язык [английский] — 2026")]
    public async Task SaveAndGetNote_HandlesSpecialCharactersInSubjectKeys(string subjectKey) {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-notes-special-{Guid.NewGuid():N}");
        try {
            var store = new KeyValueNotesStore(new FileKeyValueStorage(dir));
            var multilineText = "Строка 1\nСтрока 2: \"важно\"";

            await store.SaveNoteAsync(new SubjectNote(subjectKey, multilineText, DateTimeOffset.UtcNow));

            var loaded = await store.GetNoteAsync(subjectKey);
            Assert.NotNull(loaded);
            Assert.Equal(subjectKey, loaded.SubjectKey);
            Assert.Equal(multilineText, loaded.Text);
        }
        finally {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
